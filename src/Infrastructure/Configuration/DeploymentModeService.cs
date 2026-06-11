using Microsoft.Extensions.Configuration;

namespace OS.Infrastructure.Configuration;

public sealed class DeploymentModeService : IDeploymentModeService
{
    // ============ LEGACY FIELDS (DEPRECATED) ============
    private readonly DeploymentMode _configuredMode;
    private readonly DeploymentEdition _configuredEdition;
    private readonly DeploymentCapabilities _configuredCapabilities;
    private DeploymentMode? _licenseModeOverride;

    // ============ CANONICAL FIELDS (NEW) ============
    private readonly LicenseMode _configuredLicenseMode;
    private readonly DeploymentType? _configuredDeploymentType;
    private readonly UserRole? _configuredUserRole;
    private LicenseMode? _licenseModeOverrideCanonical;

    public DeploymentModeService(IConfiguration configuration)
    {
        var envMode = Environment.GetEnvironmentVariable("CLINICOS_DEPLOYMENT_MODE");
        var configMode = configuration["DeploymentMode"];
        var buildMode = BuildInfo.DeploymentMode;

        var envEdition = Environment.GetEnvironmentVariable("CLINICOS_DEPLOYMENT_EDITION");
        var configEdition = configuration["DeploymentEdition"];
        var editionHint = envEdition ?? configEdition;

        _configuredMode = ParseDeploymentMode(envMode ?? configMode ?? buildMode);
        _configuredEdition = !string.IsNullOrWhiteSpace(editionHint)
            ? ParseDeploymentEdition(editionHint, _configuredMode)
            : ResolveEditionFromModeOrBuild(_configuredMode);
        _configuredCapabilities = GetCapabilitiesForEdition(_configuredEdition, _configuredMode);

        // Parse canonical model from environment or infer from legacy mode
        var envLicenseMode = Environment.GetEnvironmentVariable("CLINICOS_LICENSE_MODE");
        var envDeploymentType = Environment.GetEnvironmentVariable("CLINICOS_DEPLOYMENT_TYPE");
        var envUserRole = Environment.GetEnvironmentVariable("CLINICOS_USER_ROLE");

        if (!string.IsNullOrWhiteSpace(envLicenseMode))
        {
            // New canonical format
            _configuredLicenseMode = ParseLicenseMode(envLicenseMode);
            _configuredDeploymentType = !string.IsNullOrWhiteSpace(envDeploymentType)
                ? ParseDeploymentType(envDeploymentType)
                : null;
            _configuredUserRole = !string.IsNullOrWhiteSpace(envUserRole)
                ? ParseUserRole(envUserRole)
                : null;
        }
        else
        {
            // Infer from legacy mode
            var inferred = InferCanonicalModelFromLegacyMode(_configuredMode, _configuredEdition);
            _configuredLicenseMode = inferred.License;
            _configuredDeploymentType = inferred.Deployment;
            _configuredUserRole = inferred.Role;
        }
    }

    public DeploymentMode CurrentMode => _licenseModeOverride ?? _configuredMode;
    public DeploymentEdition CurrentEdition => _licenseModeOverride.HasValue
        ? ResolveEditionFromModeWithOverride(_licenseModeOverride.Value)
        : _configuredEdition;
    public bool IsSoftDev => CurrentEdition == DeploymentEdition.Developer;
    public bool IsDemo => CurrentEdition == DeploymentEdition.Demo;
    public bool IsStandalone => CurrentMode == DeploymentMode.Standalone;
    public bool IsLan => CurrentMode == DeploymentMode.Lan;
    public bool IsAdminEdition => Capabilities.IsAdminEdition;
    public bool IsUserEdition => CurrentEdition is DeploymentEdition.LanUser or DeploymentEdition.StandaloneUser;
    public DeploymentCapabilities Capabilities => GetCapabilitiesForEdition(CurrentEdition, CurrentMode);

    // ============ CANONICAL PROPERTIES (NEW) ============
    public LicenseMode CurrentLicenseMode => _licenseModeOverrideCanonical ?? _configuredLicenseMode;
    public DeploymentType? CurrentDeploymentType => _configuredDeploymentType;
    public UserRole? CurrentUserRole => _configuredUserRole;
    public bool IsLicensed => CurrentLicenseMode == LicenseMode.Commercial;
    public bool RequiresValidation => CurrentLicenseMode == LicenseMode.Commercial;

    public void SetLicenseMode(string deploymentMode)
    {
        if (TryParseDeploymentMode(deploymentMode, out var parsedMode))
        {
            _licenseModeOverride = parsedMode;
        }
    }

    private static DeploymentMode ParseDeploymentMode(string? modeString)
    {
        if (string.IsNullOrWhiteSpace(modeString))
            return DeploymentMode.Unknown;

        return modeString.Trim().ToLowerInvariant() switch
        {
            "softdev" or "developer" => DeploymentMode.SoftDev,
            "demo" => DeploymentMode.Demo,
            "standalone" => DeploymentMode.Standalone,
            "lan" or "network" or "central" or "cloud" => DeploymentMode.Lan,
            _ => DeploymentMode.Unknown
        };
    }

    private static bool TryParseDeploymentMode(string? modeString, out DeploymentMode mode)
    {
        mode = ParseDeploymentMode(modeString);
        return mode != DeploymentMode.Unknown;
    }

    private DeploymentEdition ResolveEditionFromModeWithOverride(DeploymentMode overrideMode)
    {
        if (_configuredEdition is DeploymentEdition.Demo or DeploymentEdition.Developer)
            return _configuredEdition;

        return overrideMode switch
        {
            DeploymentMode.Lan => _configuredEdition switch
            {
                DeploymentEdition.StandaloneAdmin => DeploymentEdition.LanAdmin,
                DeploymentEdition.StandaloneUser => DeploymentEdition.LanUser,
                DeploymentEdition.LanAdmin => DeploymentEdition.LanAdmin,
                DeploymentEdition.LanUser => DeploymentEdition.LanUser,
                _ => DeploymentEdition.LanAdmin
            },
            DeploymentMode.Standalone => _configuredEdition switch
            {
                DeploymentEdition.LanAdmin => DeploymentEdition.StandaloneAdmin,
                DeploymentEdition.LanUser => DeploymentEdition.StandaloneUser,
                DeploymentEdition.StandaloneAdmin => DeploymentEdition.StandaloneAdmin,
                DeploymentEdition.StandaloneUser => DeploymentEdition.StandaloneUser,
                _ => DeploymentEdition.StandaloneAdmin
            },
            _ => EditionFromMode(overrideMode)
        };
    }

    private static DeploymentEdition ParseDeploymentEdition(string? editionString, DeploymentMode mode)
    {
        if (!string.IsNullOrWhiteSpace(editionString))
        {
            return editionString.Trim().ToLowerInvariant() switch
            {
                "lanadmin" or "lan_admin" => DeploymentEdition.LanAdmin,
                "lanuser" or "lan_user" => DeploymentEdition.LanUser,
                "standaloneadmin" or "standalone_admin" => DeploymentEdition.StandaloneAdmin,
                "standaloneuser" or "standalone_user" => DeploymentEdition.StandaloneUser,
                "demo" => DeploymentEdition.Demo,
                "developer" or "softdev" => DeploymentEdition.Developer,
                _ => DeploymentEdition.Unknown
            };
        }

        return mode switch
        {
            DeploymentMode.Demo => DeploymentEdition.Demo,
            DeploymentMode.SoftDev => DeploymentEdition.Developer,
            _ => DeploymentEdition.Unknown
        };
    }

    private static DeploymentEdition ResolveEditionFromModeOrBuild(DeploymentMode mode)
    {
        if (mode != DeploymentMode.Unknown)
            return EditionFromMode(mode);

        return ParseDeploymentEdition(BuildInfo.DeploymentEdition, mode);
    }

    private static DeploymentEdition EditionFromMode(DeploymentMode mode) =>
        mode switch
        {
            DeploymentMode.Demo => DeploymentEdition.Demo,
            DeploymentMode.SoftDev => DeploymentEdition.Developer,
            DeploymentMode.Lan => DeploymentEdition.LanAdmin,
            DeploymentMode.Standalone => DeploymentEdition.StandaloneAdmin,
            _ => DeploymentEdition.Unknown
        };

    private static DeploymentCapabilities GetCapabilitiesForEdition(DeploymentEdition edition, DeploymentMode mode)
    {
        return edition switch
        {
            DeploymentEdition.Developer => new DeploymentCapabilities
            {
                RequiresLicense = false,
                RequiresHWID = false,
                AllowsWriteOperations = true,
                SupportsLan = true,
                SupportsUserProvisioning = true,
                SupportsCentralServer = true,
                IsAdminEdition = true,
                AllowsClinicalOperations = true,
                AllowsLicensingAdministration = true,
                AllowsUserManagement = true,
                AllowsDataMigration = true,
                AllowsInteroperabilityAdmin = true,
                AllowsSensitiveExport = true,
                AllowsDeveloperDiagnostics = true,
                UsesDemoDataOnly = false
            },
            DeploymentEdition.Demo => new DeploymentCapabilities
            {
                RequiresLicense = false,
                RequiresHWID = false,
                AllowsWriteOperations = false,
                SupportsLan = false,
                SupportsUserProvisioning = false,
                SupportsCentralServer = false,
                IsAdminEdition = false,
                AllowsClinicalOperations = true,
                AllowsLicensingAdministration = false,
                AllowsUserManagement = false,
                AllowsDataMigration = false,
                AllowsInteroperabilityAdmin = false,
                AllowsSensitiveExport = false,
                AllowsDeveloperDiagnostics = false,
                UsesDemoDataOnly = true
            },
            DeploymentEdition.LanAdmin or DeploymentEdition.StandaloneAdmin => new DeploymentCapabilities
            {
                RequiresLicense = true,
                RequiresHWID = true,
                AllowsWriteOperations = true,
                SupportsLan = edition == DeploymentEdition.LanAdmin,
                SupportsUserProvisioning = true,
                SupportsCentralServer = edition == DeploymentEdition.LanAdmin,
                IsAdminEdition = true,
                AllowsClinicalOperations = true,
                AllowsLicensingAdministration = true,
                AllowsUserManagement = true,
                AllowsDataMigration = true,
                AllowsInteroperabilityAdmin = true,
                AllowsSensitiveExport = true,
                AllowsDeveloperDiagnostics = false,
                UsesDemoDataOnly = false
            },
            DeploymentEdition.LanUser or DeploymentEdition.StandaloneUser => new DeploymentCapabilities
            {
                RequiresLicense = true,
                RequiresHWID = true,
                AllowsWriteOperations = true,
                SupportsLan = edition == DeploymentEdition.LanUser,
                SupportsUserProvisioning = false,
                SupportsCentralServer = edition == DeploymentEdition.LanUser,
                IsAdminEdition = false,
                AllowsClinicalOperations = true,
                AllowsLicensingAdministration = false,
                AllowsUserManagement = false,
                AllowsDataMigration = false,
                AllowsInteroperabilityAdmin = false,
                AllowsSensitiveExport = false,
                AllowsDeveloperDiagnostics = false,
                UsesDemoDataOnly = false
            },
            _ when mode == DeploymentMode.Demo => GetCapabilitiesForEdition(DeploymentEdition.Demo, mode),
            _ when mode == DeploymentMode.SoftDev => GetCapabilitiesForEdition(DeploymentEdition.Developer, mode),
            _ => new DeploymentCapabilities
            {
                RequiresLicense = false,
                RequiresHWID = false,
                AllowsWriteOperations = false,
                SupportsLan = false,
                SupportsUserProvisioning = false,
                SupportsCentralServer = false,
                IsAdminEdition = false,
                AllowsClinicalOperations = false,
                AllowsLicensingAdministration = false,
                AllowsUserManagement = false,
                AllowsDataMigration = false,
                AllowsInteroperabilityAdmin = false,
                AllowsSensitiveExport = false,
                AllowsDeveloperDiagnostics = false,
                UsesDemoDataOnly = false
            }
        };
    }

    // ============ CANONICAL MODEL PARSERS (NEW) ============

    private static LicenseMode ParseLicenseMode(string? modeString)
    {
        if (string.IsNullOrWhiteSpace(modeString))
            return LicenseMode.Unknown;

        return modeString.Trim().ToLowerInvariant() switch
        {
            "commercial" => LicenseMode.Commercial,
            "developer" => LicenseMode.Developer,
            "demo" => LicenseMode.Demo,
            _ => LicenseMode.Unknown
        };
    }

    private static DeploymentType? ParseDeploymentType(string? typeString)
    {
        if (string.IsNullOrWhiteSpace(typeString))
            return null;

        return typeString.Trim().ToLowerInvariant() switch
        {
            "standalone" => DeploymentType.Standalone,
            "lan" or "network" => DeploymentType.Lan,
            _ => null
        };
    }

    private static UserRole? ParseUserRole(string? roleString)
    {
        if (string.IsNullOrWhiteSpace(roleString))
            return null;

        return roleString.Trim().ToLowerInvariant() switch
        {
            "admin" => UserRole.Admin,
            "user" => UserRole.User,
            _ => null
        };
    }

    /// <summary>
    /// Infers the canonical model (LicenseMode, DeploymentType, UserRole) from the legacy model.
    /// </summary>
    private static (LicenseMode License, DeploymentType? Deployment, UserRole? Role) InferCanonicalModelFromLegacyMode(
        DeploymentMode legacyMode, DeploymentEdition legacyEdition)
    {
        return (legacyMode, legacyEdition) switch
        {
            (DeploymentMode.SoftDev, DeploymentEdition.Developer) =>
                (LicenseMode.Developer, null, null),

            (DeploymentMode.Demo, DeploymentEdition.Demo) =>
                (LicenseMode.Demo, null, null),

            (DeploymentMode.Standalone, DeploymentEdition.StandaloneAdmin) =>
                (LicenseMode.Commercial, DeploymentType.Standalone, UserRole.Admin),

            (DeploymentMode.Standalone, DeploymentEdition.StandaloneUser) =>
                (LicenseMode.Commercial, DeploymentType.Standalone, UserRole.User),

            (DeploymentMode.Lan, DeploymentEdition.LanAdmin) =>
                (LicenseMode.Commercial, DeploymentType.Lan, UserRole.Admin),

            (DeploymentMode.Lan, DeploymentEdition.LanUser) =>
                (LicenseMode.Commercial, DeploymentType.Lan, UserRole.User),

            // Fallback: infer from mode only
            (DeploymentMode.SoftDev, _) =>
                (LicenseMode.Developer, null, null),

            (DeploymentMode.Demo, _) =>
                (LicenseMode.Demo, null, null),

            (DeploymentMode.Standalone, _) =>
                (LicenseMode.Commercial, DeploymentType.Standalone, UserRole.Admin),

            (DeploymentMode.Lan, _) =>
                (LicenseMode.Commercial, DeploymentType.Lan, UserRole.Admin),

            _ => (LicenseMode.Unknown, null, null)
        };
    }
}
