using OS.Infrastructure.Security;

namespace OS.Infrastructure.Configuration;

public sealed class EditionAccessService : IEditionAccessService
{
    private readonly IDeploymentModeService _deployment;

    public EditionAccessService(IDeploymentModeService deployment)
    {
        _deployment = deployment ?? throw new ArgumentNullException(nameof(deployment));
    }

    public bool CanAccessModule(ModuleCode module, PermissionLevel level)
    {
        var caps = _deployment.Capabilities;

        if (module is ModuleCode.Licensing)
            return caps.IsAdminEdition && caps.AllowsLicensingAdministration;

        if (module is ModuleCode.UserManagement)
            return caps.IsAdminEdition && caps.AllowsUserManagement;

        if (module is ModuleCode.Migration)
            return caps.IsAdminEdition && caps.AllowsDataMigration;

        if (module is ModuleCode.Interoperability)
            return caps.IsAdminEdition && caps.AllowsInteroperabilityAdmin;

        if (module is ModuleCode.Backup)
            return caps.IsAdminEdition;

        if (module is ModuleCode.Audit or ModuleCode.Reports)
            return caps.IsAdminEdition || level == PermissionLevel.Read;

        return caps.AllowsClinicalOperations || caps.IsAdminEdition;
    }

    public bool CanPerformWrite(ModuleCode module)
    {
        if (!_deployment.Capabilities.AllowsWriteOperations)
            return false;

        return CanAccessModule(module, PermissionLevel.Write);
    }

    public bool CanExportSensitiveData() => _deployment.Capabilities.AllowsSensitiveExport;
}
