using OS.Application.DTOs;

namespace OS.Application.Interfaces;

public interface IModuleManagementService
{
    Task<List<ModuleConfigurationDto>> GetActiveModulesAsync();
    Task<ModuleConfigurationDto> CreateModuleAsync(CreateModuleDto dto, Guid createdBy);
    Task<bool> ActivateModuleAsync(Guid moduleId, Guid activatedBy);
    Task<bool> DeactivateModuleAsync(Guid moduleId, Guid deactivatedBy, string reason);
}
