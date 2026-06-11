using Microsoft.Extensions.Configuration;
using OS.Infrastructure.Data;
using OS.Infrastructure.Security;

namespace OS.Infrastructure.Configuration;

public interface IDeploymentConnectionStringProvider
{
    string GetClinicDbConnectionString();
    string GetLicenseDbConnectionString();
    string GetAuditDbConnectionString();
}

public sealed class DeploymentConnectionStringProvider : IDeploymentConnectionStringProvider
{
    private readonly IConfiguration _configuration;
    private readonly IDataProtectionService _dataProtectionService;
    private readonly IDeploymentModeService _deploymentModeService;

    public DeploymentConnectionStringProvider(
        IConfiguration configuration,
        IDataProtectionService dataProtectionService,
        IDeploymentModeService deploymentModeService)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _dataProtectionService = dataProtectionService ?? throw new ArgumentNullException(nameof(dataProtectionService));
        _deploymentModeService = deploymentModeService ?? throw new ArgumentNullException(nameof(deploymentModeService));
    }

    public string GetClinicDbConnectionString() => GetConnectionString(
        localConfigKey: "ClinicDb",
        localEnvKey: "CLINICOS_DB_CONNECTION",
        centralConfigKey: "ClinicDbCentral",
        centralEnvKey: "CLINICOS_DB_CONNECTION_CENTRAL",
        fallbackConfigKey: "ClinicDb",
        fallbackEnvKey: "CLINICOS_DB_CONNECTION");

    public string GetLicenseDbConnectionString() => GetConnectionString(
        localConfigKey: "LicenseDb",
        localEnvKey: "LICENSES_DB_CONNECTION",
        centralConfigKey: "LicenseDbCentral",
        centralEnvKey: "LICENSES_DB_CONNECTION_CENTRAL",
        fallbackConfigKey: "LicenseDb",
        fallbackEnvKey: "LICENSES_DB_CONNECTION");

    public string GetAuditDbConnectionString() => GetConnectionString(
        localConfigKey: "AuditDb",
        localEnvKey: "AUDIT_DB_CONNECTION",
        centralConfigKey: "AuditDbCentral",
        centralEnvKey: "AUDIT_DB_CONNECTION_CENTRAL",
        fallbackConfigKey: "AuditDb",
        fallbackEnvKey: "AUDIT_DB_CONNECTION");

    private string GetConnectionString(
        string localConfigKey,
        string localEnvKey,
        string centralConfigKey,
        string centralEnvKey,
        string fallbackConfigKey,
        string fallbackEnvKey)
    {
        var connectionString = _deploymentModeService.IsLan
            ? GetRawConnectionString(centralConfigKey, centralEnvKey, fallbackConfigKey, fallbackEnvKey)
            : GetRawConnectionString(localConfigKey, localEnvKey, fallbackConfigKey, fallbackEnvKey);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException($"Missing connection string for deployment mode '{_deploymentModeService.CurrentMode}'. " +
                $"Provide '{localConfigKey}' or '{localEnvKey}' for local mode, or '{centralConfigKey}' or '{centralEnvKey}' for central/LAN mode.");
        }

        return connectionString;
    }

    private string GetRawConnectionString(string primaryConfigKey, string primaryEnvKey, string fallbackConfigKey, string fallbackEnvKey)
    {
        var connectionString = _configuration.GetConnectionString(primaryConfigKey)
            ?? Environment.GetEnvironmentVariable(primaryEnvKey);

        if (!string.IsNullOrWhiteSpace(connectionString))
            return DecryptConnectionString(connectionString);

        connectionString = _configuration.GetConnectionString(fallbackConfigKey)
            ?? Environment.GetEnvironmentVariable(fallbackEnvKey);

        return DecryptConnectionString(connectionString ?? string.Empty);
    }

    private string DecryptConnectionString(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            return string.Empty;

        const string encryptionPrefix = "enc:";
        if (connectionString.StartsWith(encryptionPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var encryptedValue = connectionString[encryptionPrefix.Length..];
            return _dataProtectionService.UnprotectForMachine(encryptedValue);
        }

        return connectionString;
    }
}
