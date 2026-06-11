using System.Security;
using Serilog;

namespace OS.Infrastructure.Security;

/// <summary>
/// Servicio de integración que valida la licencia al iniciar la aplicación.
/// Coordina: LicenseSecurityProvider, LicenseEnforcementEngine, LicenseStateEncryption y FeatureGuard.
/// </summary>
public sealed class LicenseBootstrapper
{
    private readonly LicenseSecurityProvider _securityProvider;
    private readonly LicenseEnforcementEngine _enforcementEngine;
    private readonly LicenseStateEncryption _stateEncryption;
    private readonly FeatureGuard _featureGuard;
    private readonly ILogger _logger;

    public LicenseBootstrapper(
        LicenseSecurityProvider securityProvider,
        LicenseEnforcementEngine enforcementEngine,
        LicenseStateEncryption stateEncryption,
        FeatureGuard featureGuard,
        ILogger logger)
    {
        _securityProvider = securityProvider;
        _enforcementEngine = enforcementEngine;
        _stateEncryption = stateEncryption;
        _featureGuard = featureGuard;
        _logger = logger;
    }

    /// <summary>
    /// Inicializa y valida la licencia al arrancar la aplicación.
    /// Este método debe ser llamado ANTES de mostrar cualquier UI.
    /// </summary>
    public Task<BootstrapResult> InitializeLicenseAsync()
    {
        _logger.Information("=== Inicio de Bootstrap de Licencia ===");

        try
        {
            // Paso 1: Intentar cargar estado previo cifrado
            var previousState = _stateEncryption.LoadStateEncrypted();

            if (previousState != null)
            {
                _logger.Information("Estado previo encontrado, validando integridad...");

                // Verificar integridad del estado previo
                if (_enforcementEngine.VerifyStateIntegrity(previousState))
                {
                    _logger.Information("Integridad de estado anterior verificada");

                    // Restaurar estado
                    var restored = RestoreStateFromSnapshot(previousState);

                    if (restored && !_enforcementEngine.ShouldEnterLockdown())
                    {
                        return Task.FromResult(new BootstrapResult
                        {
                            Success = true,
                            Message = "Licencia restaurada desde estado previo",
                            State = _enforcementEngine.GetCurrentState()
                        });
                    }
                }
                else
                {
                    _logger.Warning("Integridad de estado anterior fallida. Requiere nueva validación.");
                }
            }

            // Paso 2: Buscar archivo de licencia (.key o .renew)
            var licenseFile = FindLicenseFile();

            if (string.IsNullOrEmpty(licenseFile))
            {
                _logger.Fatal("No se encontró archivo de licencia válido (.key o .renew)");
                return Task.FromResult(new BootstrapResult
                {
                    Success = false,
                    Message = "No se encontró archivo de licencia. El sistema entrará en LOCKDOWN.",
                    IsLockdownRequired = true
                });
            }

            // Paso 3: Validar licencia
            var state = _enforcementEngine.ValidateLicense(licenseFile);

            // Paso 4: Guardar estado cifrado
            _stateEncryption.SaveStateEncrypted(state);

            _logger.Information("Bootstrap completado exitosamente");

            return Task.FromResult(new BootstrapResult
            {
                Success = true,
                Message = $"Licencia validada: {state.LicenseId}",
                State = state,
                RequiresGraceMessage = DateTime.UtcNow > state.ExpiryDate && DateTime.UtcNow < state.GraceDate
            });
        }
        catch (SecurityException ex)
        {
            _logger.Fatal(ex, "Error de seguridad durante bootstrap de licencia");
            return Task.FromResult(new BootstrapResult
            {
                Success = false,
                Message = ex.Message,
                IsLockdownRequired = true,
                Exception = ex
            });
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error inesperado durante bootstrap de licencia");
            return Task.FromResult(new BootstrapResult
            {
                Success = false,
                Message = "Error inesperado en validación de licencia",
                IsLockdownRequired = true,
                Exception = ex
            });
        }
    }

    /// <summary>
    /// Intenta restaurar el estado desde un snapshot previo.
    /// </summary>
    private bool RestoreStateFromSnapshot(LicenseStateSnapshot snapshot)
    {
        try
        {
            // Aquí iríamos restaurando el estado, si es necesario
            // Por ahora, simplemente retornamos true si el snapshot es válido
            return snapshot != null && !string.IsNullOrEmpty(snapshot.LicenseId);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error al restaurar estado desde snapshot");
            return false;
        }
    }

    /// <summary>
    /// Busca el archivo de licencia en ubicaciones estándar.
    /// </summary>
    private string? FindLicenseFile()
    {
        var searchPaths = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "SoftwareOS", "ClinicOS", "Licensing"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "SoftwareOS", "ClinicOS", "Licensing"),
            Path.Combine(AppContext.BaseDirectory, "Licenses"),
            Path.Combine(AppContext.BaseDirectory)
        };

        foreach (var basePath in searchPaths)
        {
            try
            {
                // Buscar .key (maestro) primero
                var keyFile = Path.Combine(basePath, "ClinicOS.key");
                if (File.Exists(keyFile))
                {
                    _logger.Information("Archivo de licencia encontrado: {File}", keyFile);
                    return keyFile;
                }

                // Buscar .renew (renovación)
                var renewFile = Path.Combine(basePath, "ClinicOS.renew");
                if (File.Exists(renewFile))
                {
                    _logger.Information("Archivo de renovación encontrado: {File}", renewFile);
                    return renewFile;
                }
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Error buscando archivo de licencia en {Path}", basePath);
            }
        }

        _logger.Warning("No se encontraron archivos de licencia en rutas estándar");
        return null;
    }

    /// <summary>
    /// Obtiene el estado actual de protecciones de características.
    /// </summary>
    public FeatureGuardStatus GetFeatureStatus()
    {
        return _featureGuard.GetStatus();
    }
}

/// <summary>
/// Resultado del bootstrap de licencia.
/// </summary>
public sealed class BootstrapResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public LicenseStateSnapshot? State { get; set; }
    public bool IsLockdownRequired { get; set; }
    public bool RequiresGraceMessage { get; set; }
    public Exception? Exception { get; set; }
}
