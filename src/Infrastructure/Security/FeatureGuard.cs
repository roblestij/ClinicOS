using OS.Domain.Enums;
using Serilog;

namespace OS.Infrastructure.Security;

/// <summary>
/// Protector de características que aplica restricciones basadas en:
/// - Modo de despliegue (Standalone, Network, Cloud)
/// - Rol del usuario (Admin vs. Clinical)
/// - Estado de expiración de licencia
/// </summary>
public sealed class FeatureGuard
{
    private readonly LicenseEnforcementEngine _licenseEngine;
    private readonly ILogger _logger;

    public FeatureGuard(LicenseEnforcementEngine licenseEngine, ILogger logger)
    {
        _licenseEngine = licenseEngine;
        _logger = logger;
    }

    /// <summary>
    /// Verifica si un módulo puede ser accedido dado el estado actual.
    /// </summary>
    public bool CanAccessModule(ModuleCode module, PermissionLevel? requiredLevel = null, string? userRole = null)
    {
        // Verificar LOCKDOWN absoluto
        if (_licenseEngine.ShouldEnterLockdown())
        {
            _logger.Warning("Acceso denegado al módulo {Module}: Sistema en LOCKDOWN", module);
            return false;
        }

        var state = _licenseEngine.GetCurrentState();
        if (state == null)
        {
            _logger.Warning("Acceso denegado: No hay licencia válida cargada");
            return false;
        }

        // Restringir acceso a módulo UserManagement (equivalente a AdminModule) si no es administrador
        if (module == ModuleCode.UserManagement && !IsAdminRole(userRole))
        {
            _logger.Warning("Acceso denegado al UserManagement para rol: {Role}", userRole ?? "unknown");
            return false;
        }

        // Restringir Interoperability en modo Standalone (equivalente a NetworkService)
        if (state.DeploymentMode == "Standalone" && module == ModuleCode.Interoperability)
        {
            _logger.Warning("Interoperability deshabilitado en modo Standalone");
            return false;
        }

        // Verificar features específicas si está disponible
        if (state.Features.TryGetValue(module.ToString(), out var isEnabled))
        {
            if (!isEnabled)
            {
                _logger.Warning("Módulo {Module} deshabilitado por licencia", module);
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Verifica si NetworkService está habilitado (solo en modo Network o Cloud).
    /// </summary>
    public bool IsNetworkServiceEnabled()
    {
        var state = _licenseEngine.GetCurrentState();
        if (state == null) return false;

        return state.DeploymentMode is "Network" or "Cloud";
    }

    /// <summary>
    /// Verifica si el módulo UserManagement está habilitado (requiere rol admin y no LOCKDOWN).
    /// </summary>
    public bool IsAdminModuleEnabled(string? userRole = null)
    {
        if (!IsAdminRole(userRole))
        {
            _logger.Warning("UserManagement solicitado por usuario sin rol admin");
            return false;
        }

        if (_licenseEngine.ShouldEnterLockdown())
        {
            _logger.Warning("UserManagement deshabilitado: Sistema en LOCKDOWN");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Verifica si una operación de generación de claves puede ejecutarse.
    /// Bloqueado si: no es admin, sistema en LOCKDOWN, o DB de personal vacía.
    /// </summary>
    public bool CanGenerateLicenseKeys(string? userRole, int clinicPersonnelCount)
    {
        // Bloquear si no es admin
        if (!IsAdminRole(userRole))
        {
            _logger.Warning("Generación de claves solicitada por usuario sin rol admin");
            return false;
        }

        // Bloquear si sistema en LOCKDOWN
        if (_licenseEngine.ShouldEnterLockdown())
        {
            _logger.Error("Generación de claves bloqueada: Sistema en LOCKDOWN");
            return false;
        }

        // BLOQUEO CRÍTICO: No hay personal registrado
        if (clinicPersonnelCount == 0)
        {
            _logger.Error("Generación de claves bloqueada: No hay personal clínico registrado. Debe registrar personal primero.");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Obtiene todas las restricciones activas para reporting.
    /// </summary>
    public FeatureGuardStatus GetStatus()
    {
        var state = _licenseEngine.GetCurrentState();
        var now = DateTime.UtcNow;

        var status = new FeatureGuardStatus
        {
            IsLicenseLoaded = state != null,
            IsInLockdown = _licenseEngine.ShouldEnterLockdown(),
            DeploymentMode = state?.DeploymentMode ?? "Unknown",
            LicenseId = state?.LicenseId ?? "None",
            ExpiryDate = state?.ExpiryDate ?? DateTime.MinValue,
            GraceDate = state?.GraceDate ?? DateTime.MinValue,
            NetworkServiceEnabled = state != null && (state.DeploymentMode is "Network" or "Cloud"),
            DaysUntilExpiry = state != null ? (int)(state.ExpiryDate - now).TotalDays : -1,
            DaysUntilGrace = state != null ? (int)(state.GraceDate - now).TotalDays : -1,
            MaxEquipmentAllowed = state?.MaxEquipment ?? 0,
            Features = new Dictionary<string, bool>(state?.Features ?? new())
        };

        return status;
    }

    private bool IsAdminRole(string? userRole)
    {
        return userRole?.Equals("Administrator", StringComparison.OrdinalIgnoreCase) == true
               || userRole?.Equals("Admin", StringComparison.OrdinalIgnoreCase) == true
               || userRole?.Equals("AdminModule", StringComparison.OrdinalIgnoreCase) == true;
    }
}

/// <summary>
/// Estado actual de protecciones de características.
/// </summary>
public sealed class FeatureGuardStatus
{
    public bool IsLicenseLoaded { get; set; }
    public bool IsInLockdown { get; set; }
    public string DeploymentMode { get; set; } = "Unknown";
    public string LicenseId { get; set; } = "None";
    public DateTime ExpiryDate { get; set; }
    public DateTime GraceDate { get; set; }
    public bool NetworkServiceEnabled { get; set; }
    public int DaysUntilExpiry { get; set; }
    public int DaysUntilGrace { get; set; }
    public int MaxEquipmentAllowed { get; set; }
    public Dictionary<string, bool> Features { get; set; } = new();
}
