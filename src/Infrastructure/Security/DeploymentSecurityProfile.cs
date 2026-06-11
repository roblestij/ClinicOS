using System;
using System.Collections.Generic;

namespace OS.Infrastructure.Security;

/// <summary>
/// Perfil de seguridad específico para cada DeploymentMode.
/// Define comportamiento de validación, sincronización y revocación por modo.
/// </summary>
public record DeploymentSecurityProfile
{
    /// <summary>Modo de despliegue (Standalone, Network, Cloud)</summary>
    public string DeploymentMode { get; init; } = string.Empty;

    /// <summary>Validación offline (true) vs remota (false)</summary>
    public bool IsOfflineFirst { get; init; }

    /// <summary>Número máximo de equipos permitidos</summary>
    public int MaxEquipmentCount { get; init; }

    /// <summary>Habilita sincronización entre equipos</summary>
    public bool SupportsSynchronization { get; init; }

    /// <summary>Soporta lista de revocación actualizable</summary>
    public bool SupportsRevocationList { get; init; }

    /// <summary>Intervalo para actualizar revocación desde servidor remoto (segundos)</summary>
    public int RevocationUpdateIntervalSeconds { get; init; }

    /// <summary>Período de gracia cuando la conectividad de red está perdida (días)</summary>
    public int NetworkLossGracePeriodDays { get; init; }

    /// <summary>Habilita notificaciones de control remoto (push desuscripciones)</summary>
    public bool SupportsRemoteControl { get; init; }

    /// <summary>Valida licencia remotamente en cada inicio</summary>
    public bool RequiresRemoteValidationOnStartup { get; init; }

    /// <summary>Almacenamiento: LOCAL, NETWORK_SHARE, CLOUD</summary>
    public string StateStorageMode { get; init; } = "LOCAL";

    /// <summary>Requerimientos de conectividad: NONE, LAN_ONLY, INTERNET_REQUIRED</summary>
    public string ConnectivityRequirement { get; init; } = "NONE";

    /// <summary>Ruta de almacenamiento de sincronización (si aplica)</summary>
    public string? SyncStoragePath { get; init; }

    /// <summary>Endpoint remoto para validación (si aplica)</summary>
    public string? RemoteValidationEndpoint { get; init; }
}

/// <summary>
/// Factory que crea perfiles de seguridad según DeploymentMode.
/// </summary>
public class DeploymentSecurityProfileFactory
{
    /// <summary>
    /// Crea un perfil de seguridad apropiado para el modo de despliegue especificado.
    /// </summary>
    public static DeploymentSecurityProfile CreateProfile(string deploymentMode) =>
        deploymentMode.ToUpperInvariant() switch
        {
            "STANDALONE" => CreateStandaloneProfile(),
            "NETWORK" or "LAN" => CreateNetworkProfile(),
            "CLOUD" => CreateCloudProfile(),
            _ => throw new ArgumentException($"Modo de despliegue desconocido: {deploymentMode}")
        };

    /// <summary>
    /// **Standalone Mode**: Validación completamente offline, un único equipo
    /// </summary>
    private static DeploymentSecurityProfile CreateStandaloneProfile() => new()
    {
        DeploymentMode = "Standalone",
        IsOfflineFirst = true,
        MaxEquipmentCount = 1,
        SupportsSynchronization = false,
        SupportsRevocationList = false,
        RevocationUpdateIntervalSeconds = 0,
        NetworkLossGracePeriodDays = 0, // No aplica, sin conectividad
        SupportsRemoteControl = false,
        RequiresRemoteValidationOnStartup = false,
        StateStorageMode = "LOCAL",
        ConnectivityRequirement = "NONE",
        SyncStoragePath = null,
        RemoteValidationEndpoint = null
    };

    /// <summary>
    /// **Network Mode**: Validación local con sincronización en LAN, múltiples equipos
    /// </summary>
    private static DeploymentSecurityProfile CreateNetworkProfile() => new()
    {
        DeploymentMode = "Network",
        IsOfflineFirst = true, // Primero valida localmente
        MaxEquipmentCount = 255, // Múltiples equipos en LAN
        SupportsSynchronization = true, // Sincroniza estado entre equipos
        SupportsRevocationList = true, // Mantiene lista de revocación actualizada
        RevocationUpdateIntervalSeconds = 3600, // Cada hora
        NetworkLossGracePeriodDays = 30, // Continúa funcionando sin red interna por 30 días
        SupportsRemoteControl = false, // Sin control remoto en LAN
        RequiresRemoteValidationOnStartup = false,
        StateStorageMode = "NETWORK_SHARE", // Comparte estado en red
        ConnectivityRequirement = "LAN_ONLY", // Requiere LAN, no Internet
        SyncStoragePath = @"\\clinicos-server\shared\licensing\sync",
        RemoteValidationEndpoint = null
    };

    /// <summary>
    /// **Cloud Mode**: Validación remota, escala ilimitada, revocación en tiempo real
    /// </summary>
    private static DeploymentSecurityProfile CreateCloudProfile() => new()
    {
        DeploymentMode = "Cloud",
        IsOfflineFirst = false, // Primero intenta validación remota
        MaxEquipmentCount = int.MaxValue, // Escala ilimitada
        SupportsSynchronization = true, // Sincronización con backend
        SupportsRevocationList = true, // Revocación en tiempo real
        RevocationUpdateIntervalSeconds = 300, // Cada 5 minutos
        NetworkLossGracePeriodDays = 3, // 3 días de gracia sin conectividad
        SupportsRemoteControl = true, // Control remoto: desuscripción, bloqueo, etc.
        RequiresRemoteValidationOnStartup = true, // Valida en cada inicio
        StateStorageMode = "CLOUD", // Estado persistente en cloud
        ConnectivityRequirement = "INTERNET_REQUIRED",
        SyncStoragePath = null,
        RemoteValidationEndpoint = "https://licensing.clinicos.cloud/api/v1/validate"
    };
}

/// <summary>
/// Estrategia de validación seleccionada según DeploymentMode.
/// </summary>
public interface IDeploymentValidationStrategy
{
    /// <summary>
    /// Valida una licencia y retorna el resultado.
    /// </summary>
    Task<LicenseValidationResult> ValidateLicenseAsync(
        LicenseFilePayload payload,
        string signature,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Determina si debería entrar en modo offline fallback.
    /// </summary>
    bool ShouldEnterOfflineFallback(TimeSpan timeSinceLastValidation, int graceperiodDays);
}

/// <summary>
/// Resultado de validación de licencia.
/// </summary>
public record LicenseValidationResult
{
    public bool IsValid { get; init; }
    public string ErrorMessage { get; init; } = string.Empty;
    public DateTime ValidatedAt { get; init; } = DateTime.UtcNow;
    public string ValidationMode { get; init; } = string.Empty; // "LOCAL" o "REMOTE"
    public int? RemainingGraceDays { get; init; }
}
