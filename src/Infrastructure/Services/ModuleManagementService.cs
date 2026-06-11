using AutoMapper;
using Microsoft.EntityFrameworkCore;
using OS.Application.DTOs;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;
using IAuditService = OS.Application.Interfaces.IAuditService;

namespace OS.Infrastructure.Services;

public class ModuleManagementService : IModuleManagementService
{
    private readonly ClinicDbContext _dbContext;
    private readonly IMapper _mapper;
    private readonly IAuditService _auditService;

    public ModuleManagementService(
        ClinicDbContext dbContext,
        IMapper mapper,
        IAuditService auditService)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
    }

    public async Task<List<ModuleConfigurationDto>> GetActiveModulesAsync()
    {
        var modules = await _dbContext.ModuleConfigurations
            .Where(m => m.IsActive)
            .OrderBy(m => m.DisplayOrder)
            .ToListAsync()
            .ConfigureAwait(false);

        await _auditService.LogInfoAsync(
            "MODULE",
            "MODULE_LIST_READ",
            $"Lista de módulos activos consultada. Count: {modules.Count}.",
            null).ConfigureAwait(false);

        return _mapper.Map<List<ModuleConfigurationDto>>(modules);
    }

    public async Task<ModuleConfigurationDto> CreateModuleAsync(CreateModuleDto dto, Guid createdBy)
    {
        if (dto is null)
            throw new ArgumentNullException(nameof(dto));

        if (string.IsNullOrWhiteSpace(dto.ModuleCode))
            throw new ArgumentException("El código de módulo es obligatorio.", nameof(dto.ModuleCode));

        if (string.IsNullOrWhiteSpace(dto.ModuleName))
            throw new ArgumentException("El nombre del módulo es obligatorio.", nameof(dto.ModuleName));

        var existing = await _dbContext.ModuleConfigurations
            .AnyAsync(m => m.ModuleCode.Equals(dto.ModuleCode, StringComparison.OrdinalIgnoreCase))
            .ConfigureAwait(false);

        if (existing)
            throw new InvalidOperationException($"Ya existe un módulo con el código '{dto.ModuleCode}'.");

        if (dto.SpecialtyId.HasValue)
        {
            var specialtyExists = await _dbContext.Specialties
                .AnyAsync(s => s.Id == dto.SpecialtyId.Value)
                .ConfigureAwait(false);

            if (!specialtyExists)
                throw new InvalidOperationException($"La especialidad '{dto.SpecialtyId}' no existe.");
        }

        var moduleConfiguration = _mapper.Map<ModuleConfiguration>(dto);
        moduleConfiguration.Id = Guid.NewGuid();
        moduleConfiguration.CreatedAt = DateTime.UtcNow;
        moduleConfiguration.CreatedBy = createdBy;

        _dbContext.ModuleConfigurations.Add(moduleConfiguration);
        await _dbContext.SaveChangesAsync().ConfigureAwait(false);

        await _auditService.LogInfoAsync(
            "MODULE",
            "MODULE_CREATED",
            $"Módulo '{moduleConfiguration.ModuleName}' ({moduleConfiguration.ModuleCode}) creado por {createdBy}.",
            createdBy.ToString()).ConfigureAwait(false);

        return _mapper.Map<ModuleConfigurationDto>(moduleConfiguration);
    }

    public async Task<bool> ActivateModuleAsync(Guid moduleId, Guid activatedBy)
    {
        var module = await _dbContext.ModuleConfigurations
            .FirstOrDefaultAsync(m => m.Id == moduleId)
            .ConfigureAwait(false);

        if (module == null)
            return false;

        if (module.IsActive)
            return true;

        module.IsActive = true;
        module.UpdatedAt = DateTime.UtcNow;
        module.UpdatedBy = activatedBy;

        await _dbContext.SaveChangesAsync().ConfigureAwait(false);

        await _auditService.LogInfoAsync(
            "MODULE",
            "MODULE_ACTIVATED",
            $"Módulo '{module.ModuleName}' ({module.ModuleCode}) activado por {activatedBy}.",
            activatedBy.ToString()).ConfigureAwait(false);

        return true;
    }

    public async Task<bool> DeactivateModuleAsync(Guid moduleId, Guid deactivatedBy, string reason)
    {
        var module = await _dbContext.ModuleConfigurations
            .FirstOrDefaultAsync(m => m.Id == moduleId)
            .ConfigureAwait(false);

        if (module == null)
            return false;

        if (!module.IsActive)
            return true;

        module.IsActive = false;
        module.UpdatedAt = DateTime.UtcNow;
        module.UpdatedBy = deactivatedBy;

        await _dbContext.SaveChangesAsync().ConfigureAwait(false);

        await _auditService.LogWarningAsync(
            "MODULE",
            "MODULE_DEACTIVATED",
            $"Módulo '{module.ModuleName}' ({module.ModuleCode}) desactivado por {deactivatedBy}. Razón: {reason}",
            deactivatedBy.ToString()).ConfigureAwait(false);

        return true;
    }
}
