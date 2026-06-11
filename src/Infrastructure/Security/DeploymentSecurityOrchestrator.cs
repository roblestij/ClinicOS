using Serilog;

namespace OS.Infrastructure.Security;

/// <summary>
/// Orquestador que selecciona la estrategia de validación según DeploymentMode.
/// Responsable de crear el perfil de seguridad e inyectar la estrategia correcta.
/// </summary>
public sealed class DeploymentSecurityOrchestrator
{
    private readonly LicenseSecurityProvider _securityProvider;
    private readonly ILogger _logger;
    private DeploymentSecurityProfile? _currentProfile;
    private IDeploymentValidationStrategy? _validationStrategy;

    public DeploymentSecurityOrchestrator(LicenseSecurityProvider securityProvider, ILogger logger)
    {
        _securityProvider = securityProvider ?? throw new ArgumentNullException(nameof(securityProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Inicializa el orquestador con el modo de despliegue especificado.
    /// </summary>
    public void Initialize(string deploymentMode)
    {
        _logger.Information("=== Inicializando Bifurcación de Seguridad === Modo: {Mode}", deploymentMode);

        try
        {
            // Crear perfil de seguridad según modo
            _currentProfile = DeploymentSecurityProfileFactory.CreateProfile(deploymentMode);

            // Seleccionar e inyectar estrategia de validación
            _validationStrategy = deploymentMode.ToUpperInvariant() switch
            {
                "STANDALONE" => new LocalValidationStrategy(_securityProvider, _logger),
                "CLOUD" => new RemoteValidationStrategy(
                    _currentProfile.RemoteValidationEndpoint 
                    ?? throw new InvalidOperationException("Cloud mode requiere RemoteValidationEndpoint"),
                    _logger
                ),
                "NETWORK" or "LAN" => new HybridValidationStrategy(
                    _securityProvider,
                    _currentProfile.RemoteValidationEndpoint,
                    _logger
                ),
                _ => throw new ArgumentException($"Modo inválido: {deploymentMode}")
            };

            LogProfileDetails(_currentProfile);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error al inicializar orquestador de seguridad");
            throw;
        }
    }

    /// <summary>
    /// Retorna el perfil de seguridad actual.
    /// </summary>
    public DeploymentSecurityProfile GetCurrentProfile() =>
        _currentProfile ?? throw new InvalidOperationException("Orquestador no inicializado");

    /// <summary>
    /// Retorna la estrategia de validación actual.
    /// </summary>
    public IDeploymentValidationStrategy GetValidationStrategy() =>
        _validationStrategy ?? throw new InvalidOperationException("Estrategia no inicializada");

    /// <summary>
    /// Valida una licencia usando la estrategia apropiad para el modo.
    /// </summary>
    public async Task<LicenseValidationResult> ValidateLicenseAsync(
        LicenseFilePayload payload,
        string signature,
        CancellationToken cancellationToken = default)
    {
        if (_validationStrategy == null)
            throw new InvalidOperationException("Orquestador no inicializado");

        return await _validationStrategy.ValidateLicenseAsync(payload, signature, cancellationToken);
    }

    /// <summary>
    /// Verifica si debería entrar en fallback offline.
    /// </summary>
    public bool ShouldEnterOfflineFallback(TimeSpan timeSinceLastValidation)
    {
        if (_currentProfile == null || _validationStrategy == null)
            return false;

        return _validationStrategy.ShouldEnterOfflineFallback(
            timeSinceLastValidation,
            _currentProfile.NetworkLossGracePeriodDays
        );
    }

    /// <summary>
    /// Retorna capacidades basadas en el perfil actual.
    /// </summary>
    public DeploymentCapabilities GetCapabilities() => new()
    {
        // Traducir perfil a capacidades
        RequiresLicense = _currentProfile?.DeploymentMode != "Standalone",
        SupportsLan = _currentProfile?.DeploymentMode is "Network" or "LAN",
        RequiresRemoteValidation = _currentProfile?.RequiresRemoteValidationOnStartup ?? false,
        SupportsMultiEquipment = (_currentProfile?.MaxEquipmentCount ?? 1) > 1,
        SupportsSynchronization = _currentProfile?.SupportsSynchronization ?? false
    };

    private void LogProfileDetails(DeploymentSecurityProfile profile)
    {
        _logger.Information(
            "Perfil de Seguridad Configurado: " +
            "Modo={Mode}, OfflineFirst={OfflineFirst}, MaxEquipo={MaxEquipo}, " +
            "Sincronización={Sync}, Revocación={Revocation}, " +
            "GraciaRed={GraceDays} días, ControlRemoto={Remote}, " +
            "Almacenamiento={Storage}, Conectividad={Connectivity}",
            profile.DeploymentMode,
            profile.IsOfflineFirst,
            profile.MaxEquipmentCount,
            profile.SupportsSynchronization,
            profile.SupportsRevocationList,
            profile.NetworkLossGracePeriodDays,
            profile.SupportsRemoteControl,
            profile.StateStorageMode,
            profile.ConnectivityRequirement
        );
    }
}

/// <summary>
/// Modelo de capacidades derivadas del perfil de seguridad.
/// </summary>
public class DeploymentCapabilities
{
    public bool RequiresLicense { get; set; }
    public bool SupportsLan { get; set; }
    public bool RequiresRemoteValidation { get; set; }
    public bool SupportsMultiEquipment { get; set; }
    public bool SupportsSynchronization { get; set; }
}
