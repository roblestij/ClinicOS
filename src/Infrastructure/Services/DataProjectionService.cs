using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Enums;
using OS.Infrastructure.Data;
using OS.Infrastructure.Security;
using ApplicationAuditService = OS.Application.Interfaces.IAuditService;

namespace OS.Infrastructure.Services;

/// <summary>
/// Proyecciones de datos según rol: SECRETARY no ve clínicos, DOCTOR no ve caja, etc.
/// </summary>
public interface IDataProjectionService
{
    /// <summary>
    /// Obtiene pacientes visibles para el usuario según su rol.
    /// - SECRETARY: Pacientes sin bloqueo
    /// - DOCTOR: Pacientes con historial médico
    /// - ADMINISTRATIVE: Todos
    /// - PHARMACY/IMAGING/LABORATORY: Solo con citas
    /// </summary>
    Task<IQueryable<Patient>> GetVisiblePatientsAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Proyecta campos clínicos según rol (máscara de datos).
    /// </summary>
    Task<PatientDto?> ProjectPatientDataAsync(Guid userId, Guid patientId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Valida que el usuario pueda acceder al expediente clínico.
    /// </summary>
    Task<bool> CanAccessClinicalRecordAsync(Guid userId, Guid patientId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Valida que el usuario pueda acceder a datos financieros.
    /// </summary>
    Task<bool> CanAccessFinancialDataAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed class DataProjectionService : IDataProjectionService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IIdentityEngine _identityEngine;
    private readonly ApplicationAuditService _auditService;

    public DataProjectionService(
        IApplicationDbContext dbContext,
        IIdentityEngine identityEngine,
        ApplicationAuditService auditService)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _identityEngine = identityEngine ?? throw new ArgumentNullException(nameof(identityEngine));
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
    }

    public async Task<IQueryable<Patient>> GetVisiblePatientsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var roles = await _identityEngine.GetUserRolesAsync(userId, cancellationToken).ConfigureAwait(false);
        var query = _dbContext.Patients.AsQueryable();

        if (roles.Contains("SECRETARY"))
        {
            // Secretarias: sin pacientes bloqueados
            query = query.Where(p => !p.IsBlocked);
        }
        else if (roles.Contains("DOCTOR"))
        {
            // Doctores: solo pacientes con historial médico
            query = query.Where(p => p.MedicalHistory.Any());
        }
        else if (roles.Contains("ADMINISTRATIVE"))
        {
            // Administrativos: todos (sin restricción)
        }
        else if (roles.Contains("PHARMACY") || roles.Contains("IMAGING") || roles.Contains("LABORATORY"))
        {
            // Especialistas: solo pacientes con citas
            query = query.Where(p => p.Appointments.Any());
        }

        return query;
    }

    public async Task<PatientDto?> ProjectPatientDataAsync(Guid userId, Guid patientId, CancellationToken cancellationToken = default)
    {
        var roles = await _identityEngine.GetUserRolesAsync(userId, cancellationToken).ConfigureAwait(false);

        if (!await CanAccessClinicalRecordAsync(userId, patientId, cancellationToken).ConfigureAwait(false))
        {
            await _auditService.LogWarningAsync(
                "PROJECTION",
                "UNAUTHORIZED_ACCESS_ATTEMPT",
                $"Usuario {userId} intentó acceder a datos de paciente {patientId}").ConfigureAwait(false);

            return null;
        }

        var patient = await _dbContext.Patients
            .FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken)
            .ConfigureAwait(false);

        if (patient == null)
            return null;

        var dto = new PatientDto
        {
            Id = patient.Id,
            FirstName = patient.FirstName,
            LastName = patient.LastName,
            DateOfBirth = patient.DateOfBirth,
            Gender = patient.Gender?.ToString() ?? string.Empty,
            // Campos restringidos por rol
            MedicalRecordNumber = roles.Contains("DOCTOR") ? patient.MedicalRecordNumber : "[RESTRINGIDO]",
            Cedula = "[ENMASCARADO]", // Nunca mostrar cédula completa
            Phone = roles.Contains("SECRETARY") ? patient.Phone : "[RESTRINGIDO]",
            Email = roles.Contains("SECRETARY") ? patient.Email : "[RESTRINGIDO]",
            Address = roles.Contains("ADMINISTRATIVE") ? patient.Address : "[RESTRINGIDO]"
        };

        // Enmascarar cédula: mostrar solo últimos 4 dígitos si es DOCTOR
        if (roles.Contains("DOCTOR") && !string.IsNullOrEmpty(patient.Cedula) && patient.Cedula.Length >= 4)
        {
            dto.Cedula = $"XXX-XX-{patient.Cedula.Substring(patient.Cedula.Length - 4)}";
        }

        await _auditService.LogInfoAsync(
            "PROJECTION",
            "PATIENT_DATA_PROJECTED",
            $"Datos de paciente {patientId} proyectados para usuario {userId} con roles: {string.Join(",", roles)}").ConfigureAwait(false);

        return dto;
    }

    public async Task<bool> CanAccessClinicalRecordAsync(Guid userId, Guid patientId, CancellationToken cancellationToken = default)
    {
        var roles = await _identityEngine.GetUserRolesAsync(userId, cancellationToken).ConfigureAwait(false);

        // ADMINISTRATOR: acceso a todo
        if (roles.Contains("ADMINISTRATOR"))
            return true;

        // DOCTOR: acceso a historial médico
        if (roles.Contains("DOCTOR"))
        {
            var patient = await _dbContext.Patients
                .Where(p => p.Id == patientId)
                .AnyAsync(cancellationToken)
                .ConfigureAwait(false);
            return patient;
        }

        // SECRETARY: acceso a datos demográficos
        if (roles.Contains("SECRETARY"))
        {
            var patient = await _dbContext.Patients
                .Where(p => p.Id == patientId && !p.IsBlocked)
                .AnyAsync(cancellationToken)
                .ConfigureAwait(false);
            return patient;
        }

        // Otros roles: sin acceso directo a expediente
        return false;
    }

    public async Task<bool> CanAccessFinancialDataAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var roles = await _identityEngine.GetUserRolesAsync(userId, cancellationToken).ConfigureAwait(false);

        // Solo ADMINISTRATIVE y ADMINISTRATOR pueden ver datos financieros
        return roles.Contains("ADMINISTRATIVE") || roles.Contains("ADMINISTRATOR");
    }
}

/// <summary>
/// DTO para proyección segura de datos de paciente según rol.
/// </summary>
public sealed class PatientDto
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string? MedicalRecordNumber { get; set; }
    public string? Cedula { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
}
