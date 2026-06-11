namespace OS.Infrastructure.Configuration;

public sealed class DeploymentCapabilities
{
    public bool RequiresLicense { get; init; }
    public bool RequiresHWID { get; init; }
    public bool AllowsWriteOperations { get; init; }
    public bool SupportsLan { get; init; }
    public bool SupportsUserProvisioning { get; init; }
    public bool SupportsCentralServer { get; init; }
    public bool IsAdminEdition { get; init; }
    public bool AllowsClinicalOperations { get; init; }
    public bool AllowsLicensingAdministration { get; init; }
    public bool AllowsUserManagement { get; init; }
    public bool AllowsDataMigration { get; init; }
    public bool AllowsInteroperabilityAdmin { get; init; }
    public bool AllowsSensitiveExport { get; init; }
    public bool AllowsDeveloperDiagnostics { get; init; }
    public bool UsesDemoDataOnly { get; init; }
}
