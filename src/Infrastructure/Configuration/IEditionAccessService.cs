using OS.Infrastructure.Security;

namespace OS.Infrastructure.Configuration;

public interface IEditionAccessService
{
    bool CanAccessModule(ModuleCode module, PermissionLevel level);
    bool CanPerformWrite(ModuleCode module);
    bool CanExportSensitiveData();
}
