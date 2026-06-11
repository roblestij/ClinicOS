using Microsoft.EntityFrameworkCore;
using OS.Infrastructure.Data;
using Serilog;

namespace OS.Infrastructure.Security;

/// <summary>
/// Guardián de integridad de datos que bloquea operaciones críticas si los requisitos de datos no se cumplen.
/// Requiere: Personal clínico registrado antes de permitir generación de claves de licencia.
/// </summary>
public sealed class LicenseDataIntegrityGuard
{
    private readonly ClinicDbContext _dbContext;
    private readonly ILogger _logger;

    public LicenseDataIntegrityGuard(ClinicDbContext dbContext, ILogger logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    /// <summary>
    /// Verifica si es seguro permitir la generación de claves de licencia.
    /// REQUERIMIENTO: Debe existir personal clínico registrado.
    /// </summary>
    public async Task<(bool CanGenerate, string Reason)> CanGenerateLicenseKeysAsync()
    {
        try
        {
            // Verificar que existe personal autorizado registrado
            var personnelCount = await _dbContext.AuthorizedPersonnel
                .Include(p => p.User)
                .Where(p => !p.IsDeleted && p.User != null && p.User.IsActive)
                .CountAsync();

            if (personnelCount == 0)
            {
                _logger.Error("Bloqueo de generación de claves: No hay personal autorizado registrado");
                return (false,
                    "No se puede generar claves de licencia sin personal clínico registrado. " +
                    "Por favor, registre al menos un usuario administrativo y profesionales de salud primero.");
            }

            // Verificar que existe al menos un administrador
            var adminCount = await _dbContext.AuthorizedPersonnel
                .Include(p => p.User)
                .Where(p => !p.IsDeleted && p.User != null && p.User.IsActive && p.User.Role == "Admin")
                .CountAsync();

            if (adminCount == 0)
            {
                _logger.Warning("Advertencia: No hay administrador registrado. Se recomienda tener al menos uno.");
            }

            _logger.Information("Validación de integridad de datos para generación de claves: APROBADO (Personal: {Count})",
                personnelCount);

            return (true, "OK");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error al validar integridad de datos para generación de claves");
            return (false, "Error al validar base de datos de personal");
        }
    }

    /// <summary>
    /// Obtiene información de auditoría sobre el personal registrado.
    /// </summary>
    public async Task<PersonnelAuditInfo> GetPersonnelAuditInfoAsync()
    {
        try
        {
            var total = await _dbContext.AuthorizedPersonnel.CountAsync();
            var active = await _dbContext.AuthorizedPersonnel
                .Include(p => p.User)
                .Where(p => !p.IsDeleted && p.User != null && p.User.IsActive)
                .CountAsync();
            var admins = await _dbContext.AuthorizedPersonnel
                .Include(p => p.User)
                .Where(p => !p.IsDeleted && p.User != null && p.User.IsActive && p.User.Role == "Admin")
                .CountAsync();
            var doctors = await _dbContext.AuthorizedPersonnel
                .Include(p => p.User)
                .Where(p => !p.IsDeleted && p.User != null && p.User.IsActive && p.User.Role == "Doctor")
                .CountAsync();
            var nurses = await _dbContext.AuthorizedPersonnel
                .Include(p => p.User)
                .Where(p => !p.IsDeleted && p.User != null && p.User.IsActive && p.User.Role == "Staff")
                .CountAsync();

            return new PersonnelAuditInfo
            {
                Total = total,
                Active = active,
                Admins = admins,
                Doctors = doctors,
                Nurses = nurses,
                LastAuditTime = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error al obtener información de auditoría del personal");
            return new PersonnelAuditInfo();
        }
    }

    /// <summary>
    /// Registra un evento de auditoría cuando se intenta generar claves.
    /// </summary>
    public async Task LogLicenseKeyGenerationAttemptAsync(bool success, string userId, string? reason = null)
    {
        try
        {
            _logger.Information(
                "Intento de generación de claves de licencia - Éxito: {Success}, Usuario: {UserId}, Razón: {Reason}",
                success, userId, reason ?? "N/A");

            // Aquí se podría guardar en tabla de auditoría si existe
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error al registrar intento de generación de claves");
        }
    }
}

/// <summary>
/// Información de auditoría del personal clínico.
/// </summary>
public sealed class PersonnelAuditInfo
{
    public int Total { get; set; }
    public int Active { get; set; }
    public int Admins { get; set; }
    public int Doctors { get; set; }
    public int Nurses { get; set; }
    public DateTime LastAuditTime { get; set; }
    public bool IsEmpty => Active == 0;
    public string Summary => $"Total: {Total}, Activos: {Active} (Admins: {Admins}, Doctores: {Doctors}, Enfermeros: {Nurses})";
}
