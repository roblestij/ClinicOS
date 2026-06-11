using Microsoft.EntityFrameworkCore;
using OS.Application.DTOs;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;
using PersonnelStatus = OS.Domain.Entities.PersonnelStatus;

namespace OS.Infrastructure.Services;

/// <summary>
/// Implementación del servicio de gestión de Personal Autorizado.
/// </summary>
public class AuthorizedPersonnelService : IAuthorizedPersonnelService
{
    private readonly ClinicDbContext _dbContext;
    private readonly IAuditService _auditService;

    public AuthorizedPersonnelService(ClinicDbContext dbContext, IAuditService auditService)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _auditService = auditService;
    }

    public async Task<Guid> CreateAuthorizedPersonnelAsync(CreateAuthorizedPersonnelDto dto)
    {
        var personnel = new AuthorizedPersonnel
        {
            UserId = dto.UserId,
            EmployeeNumber = dto.EmployeeNumber,
            Department = dto.Department,
            Position = dto.Position,
            HireDate = dto.HireDate,
            SpecialtyId = dto.SpecialtyId,
            DoctorTitleId = dto.DoctorTitleId,
            ProfessionalLicenseId = dto.ProfessionalLicenseId,
            Notes = dto.Notes,
            Status = PersonnelStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = dto.UserId
        };

        _dbContext.AuthorizedPersonnel.Add(personnel);
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "AUTHORIZED_PERSONNEL",
            "CREATE",
            $"Personal Autorizado creado: {personnel.Id}, Usuario: {dto.UserId}",
            personnel.Id);

        return personnel.Id;
    }

    public async Task UpdateAuthorizedPersonnelAsync(Guid id, UpdateAuthorizedPersonnelDto dto)
    {
        var personnel = await _dbContext.AuthorizedPersonnel.FindAsync(id);
        if (personnel == null)
            throw new InvalidOperationException($"Personal Autorizado con ID {id} no encontrado.");

        personnel.EmployeeNumber = dto.EmployeeNumber;
        personnel.Department = dto.Department;
        personnel.Position = dto.Position;
        personnel.SpecialtyId = dto.SpecialtyId;
        personnel.DoctorTitleId = dto.DoctorTitleId;
        personnel.ProfessionalLicenseId = dto.ProfessionalLicenseId;
        personnel.Notes = dto.Notes;
        personnel.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "AUTHORIZED_PERSONNEL",
            "UPDATE",
            $"Personal Autorizado actualizado: {id}",
            id);
    }

    public async Task ActivateAsync(Guid id, Guid activatedBy)
    {
        var personnel = await _dbContext.AuthorizedPersonnel.FindAsync(id);
        if (personnel == null)
            throw new InvalidOperationException($"Personal Autorizado con ID {id} no encontrado.");

        personnel.Activate(activatedBy);
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "AUTHORIZED_PERSONNEL",
            "ACTIVATE",
            $"Personal Autorizado activado: {id}, por: {activatedBy}",
            id);
    }

    public async Task DeactivateAsync(Guid id, Guid deactivatedBy)
    {
        var personnel = await _dbContext.AuthorizedPersonnel.FindAsync(id);
        if (personnel == null)
            throw new InvalidOperationException($"Personal Autorizado con ID {id} no encontrado.");

        personnel.Deactivate(deactivatedBy);
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "AUTHORIZED_PERSONNEL",
            "DEACTIVATE",
            $"Personal Autorizado desactivado: {id}, por: {deactivatedBy}",
            id);
    }

    public async Task SuspendAsync(Guid id, Guid suspendedBy)
    {
        var personnel = await _dbContext.AuthorizedPersonnel.FindAsync(id);
        if (personnel == null)
            throw new InvalidOperationException($"Personal Autorizado con ID {id} no encontrado.");

        personnel.Suspend(suspendedBy);
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "AUTHORIZED_PERSONNEL",
            "SUSPEND",
            $"Personal Autorizado suspendido: {id}, por: {suspendedBy}",
            id);
    }

    public async Task<AuthorizedPersonnelDto?> GetByIdAsync(Guid id)
    {
        var personnel = await _dbContext.AuthorizedPersonnel
            .Include(p => p.User)
            .Include(p => p.Specialty)
            .Include(p => p.DoctorTitle)
            .Include(p => p.ProfessionalLicense)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (personnel == null)
            return null;

        return MapToDto(personnel);
    }

    public async Task<AuthorizedPersonnelDto?> GetByUserIdAsync(Guid userId)
    {
        var personnel = await _dbContext.AuthorizedPersonnel
            .Include(p => p.User)
            .Include(p => p.Specialty)
            .Include(p => p.DoctorTitle)
            .Include(p => p.ProfessionalLicense)
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (personnel == null)
            return null;

        return MapToDto(personnel);
    }

    public async Task<List<AuthorizedPersonnelDto>> GetAllAsync()
    {
        var personnelList = await _dbContext.AuthorizedPersonnel
            .Include(p => p.User)
            .Include(p => p.Specialty)
            .Include(p => p.DoctorTitle)
            .Include(p => p.ProfessionalLicense)
            .ToListAsync();

        return personnelList.Select(MapToDto).ToList();
    }

    public async Task<bool> ValidateUserAuthorizationAsync(Guid userId)
    {
        return await _dbContext.AuthorizedPersonnel
            .AnyAsync(p => p.UserId == userId && p.Status == PersonnelStatus.Active);
    }

    public async Task<bool> AnyAsync()
    {
        return await _dbContext.AuthorizedPersonnel.AnyAsync();
    }

    public async Task ConfigureInitialPersonnelAsync(Guid adminUserId)
    {
        var existing = await _dbContext.AuthorizedPersonnel
            .FirstOrDefaultAsync(p => p.UserId == adminUserId);

        if (existing != null)
            return;

        var adminUser = await _dbContext.Users.FindAsync(adminUserId);
        if (adminUser == null)
            throw new InvalidOperationException($"Usuario con ID {adminUserId} no encontrado.");

        var personnel = new AuthorizedPersonnel
        {
            UserId = adminUserId,
            EmployeeNumber = "ADMIN-001",
            Department = "Administración",
            Position = "Administrador",
            HireDate = DateTime.UtcNow,
            Status = PersonnelStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = adminUserId
        };

        _dbContext.AuthorizedPersonnel.Add(personnel);
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "AUTHORIZED_PERSONNEL",
            "INITIAL_CONFIG",
            $"Personal Autorizado inicial configurado para admin: {adminUserId}",
            personnel.Id);
    }

    private static AuthorizedPersonnelDto MapToDto(AuthorizedPersonnel personnel)
    {
        return new AuthorizedPersonnelDto
        {
            Id = personnel.Id,
            UserId = personnel.UserId,
            Username = personnel.User?.Username ?? string.Empty,
            FullName = personnel.User?.FullName ?? string.Empty,
            Email = personnel.User?.Email ?? string.Empty,
            EmployeeNumber = personnel.EmployeeNumber,
            Department = personnel.Department,
            Position = personnel.Position,
            HireDate = personnel.HireDate,
            Status = personnel.Status,
            SpecialtyId = personnel.SpecialtyId,
            SpecialtyName = personnel.Specialty?.Name,
            DoctorTitleId = personnel.DoctorTitleId,
            DoctorTitleName = personnel.DoctorTitle?.Title,
            ProfessionalLicenseId = personnel.ProfessionalLicenseId,
            ProfessionalLicenseNumber = personnel.ProfessionalLicense?.LicenseNumber,
            Notes = personnel.Notes,
            CreatedAt = personnel.CreatedAt,
            UpdatedAt = personnel.UpdatedAt
        };
    }
}
