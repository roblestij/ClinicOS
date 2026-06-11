using System.Security;
using System.Security.Cryptography;
using System.Text;
using Serilog;

namespace OS.Infrastructure.Security;

/// <summary>
/// Estrategia LOCAL para Standalone: Validación completamente offline.
/// Verifica firma RSA-4096 localmente sin contactar servidor remoto.
/// </summary>
public sealed class LocalValidationStrategy : IDeploymentValidationStrategy
{
    private readonly LicenseSecurityProvider _securityProvider;
    private readonly ILogger _logger;

    public LocalValidationStrategy(LicenseSecurityProvider securityProvider, ILogger logger)
    {
        _securityProvider = securityProvider ?? throw new ArgumentNullException(nameof(securityProvider));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Valida licencia localmente verificando RSA-4096 signature.
    /// Sin acceso a red, basado 100% en datos embebidos.
    /// </summary>
    public Task<LicenseValidationResult> ValidateLicenseAsync(
        LicenseFilePayload payload,
        string signature,
        CancellationToken cancellationToken = default)
    {
        _logger.Information("=== LOCAL VALIDATION (Standalone Mode) ===");

        try
        {
            // Verificar que la licencia aún no está expirada
            if (DateTime.UtcNow > payload.ExpiryDate)
            {
                _logger.Warning("Licencia expirada: {ExpiryDate}", payload.ExpiryDate);
                return Task.FromResult(new LicenseValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Licencia expirada: {payload.ExpiryDate:O}",
                    ValidationMode = "LOCAL"
                });
            }

            // Verificar firma RSA-4096
            bool signatureValid = _securityProvider.VerifySignatureFromHex(
                System.Text.Json.JsonSerializer.Serialize(payload),
                signature
            );

            if (!signatureValid)
            {
                _logger.Error("Firma RSA-4096 inválida para licencia {LicenseId}", payload.LicenseId);
                throw new SecurityException("Firma de licencia inválida - Posible alteración");
            }

            // Validación en gracia (entre ExpiryDate y GraceDate)
            bool inGracePeriod = DateTime.UtcNow <= payload.GraceDate && DateTime.UtcNow > payload.ExpiryDate;
            int remainingGraceDays = inGracePeriod
                ? (int)(payload.GraceDate - DateTime.UtcNow).TotalDays
                : -1;

            _logger.Information(
                "Licencia válida localmente | Modo: Standalone | Expira: {Expiry} | Gracia: {Grace}",
                payload.ExpiryDate, payload.GraceDate
            );

            return Task.FromResult(new LicenseValidationResult
            {
                IsValid = true,
                ErrorMessage = string.Empty,
                ValidationMode = "LOCAL",
                ValidatedAt = DateTime.UtcNow,
                RemainingGraceDays = remainingGraceDays
            });
        }
        catch (SecurityException sex)
        {
            _logger.Error("Error de seguridad en validación local: {Message}", sex.Message);
            return Task.FromResult(new LicenseValidationResult
            {
                IsValid = false,
                ErrorMessage = sex.Message,
                ValidationMode = "LOCAL"
            });
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error inesperado en validación local");
            return Task.FromResult(new LicenseValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Error en validación local: {ex.Message}",
                ValidationMode = "LOCAL"
            });
        }
    }

    /// <summary>
    /// En Standalone, no hay fallback: sin internet = sin validación remota posible.
    /// </summary>
    public bool ShouldEnterOfflineFallback(TimeSpan timeSinceLastValidation, int gracePeriodDays)
    {
        // Standalone siempre está en offline, no hay "fallback"
        return false;
    }
}

/// <summary>
/// Estrategia REMOTE para Cloud: Validación contra servidor remoto.
/// Requiere conectividad HTTPS, revocación en tiempo real.
/// </summary>
public sealed class RemoteValidationStrategy : IDeploymentValidationStrategy
{
    private readonly string _remoteEndpoint;
    private readonly ILogger _logger;
    private readonly HttpClient _httpClient;

    public RemoteValidationStrategy(string remoteEndpoint, ILogger logger)
    {
        _remoteEndpoint = remoteEndpoint ?? throw new ArgumentNullException(nameof(remoteEndpoint));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(10)
        };
    }

    /// <summary>
    /// Valida licencia contra servidor remoto.
    /// Requiere conectividad a Internet y endpoint de validación HTTPS.
    /// </summary>
    public async Task<LicenseValidationResult> ValidateLicenseAsync(
        LicenseFilePayload payload,
        string signature,
        CancellationToken cancellationToken = default)
    {
        _logger.Information(
            "=== REMOTE VALIDATION (Cloud Mode) === Endpoint: {Endpoint}",
            _remoteEndpoint
        );

        try
        {
            // Preparar solicitud
            var request = new
            {
                licenseId = payload.LicenseId,
                hwidAdmin = payload.HwidAdmin,
                deploymentMode = payload.DeploymentMode,
                maxEquipment = payload.MaxEquipment,
                expiryDate = payload.ExpiryDate,
                graceDate = payload.GraceDate,
                signature = signature,
                timestamp = DateTime.UtcNow
            };

            var content = new StringContent(
                System.Text.Json.JsonSerializer.Serialize(request),
                Encoding.UTF8,
                "application/json"
            );

            // Llamar servidor remoto
            var response = await _httpClient.PostAsync(
                $"{_remoteEndpoint}/validate",
                content,
                cancellationToken
            );

            if (!response.IsSuccessStatusCode)
            {
                _logger.Error("Error en validación remota: HTTP {StatusCode}", response.StatusCode);
                return new LicenseValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Error de servidor remoto: {response.StatusCode}",
                    ValidationMode = "REMOTE"
                };
            }

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var remoteResult = System.Text.Json.JsonSerializer.Deserialize<RemoteValidationResponse>(responseContent);

            if (remoteResult?.IsValid == true)
            {
                _logger.Information("Licencia validada remotamente | LicenseId: {LicenseId}", payload.LicenseId);
                return new LicenseValidationResult
                {
                    IsValid = true,
                    ValidationMode = "REMOTE",
                    ValidatedAt = DateTime.UtcNow,
                    RemainingGraceDays = remoteResult.RemainingGraceDays
                };
            }
            else
            {
                _logger.Warning("Validación remota rechazada: {Reason}", remoteResult?.RejectReason);
                return new LicenseValidationResult
                {
                    IsValid = false,
                    ErrorMessage = remoteResult?.RejectReason ?? "Rechazado por servidor",
                    ValidationMode = "REMOTE"
                };
            }
        }
        catch (HttpRequestException hex)
        {
            _logger.Error(hex, "Error de conectividad en validación remota");
            return new LicenseValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Error de conectividad: {hex.Message}",
                ValidationMode = "REMOTE"
            };
        }
        catch (OperationCanceledException)
        {
            _logger.Error("Timeout en validación remota (>10s)");
            return new LicenseValidationResult
            {
                IsValid = false,
                ErrorMessage = "Timeout en validación remota",
                ValidationMode = "REMOTE"
            };
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error inesperado en validación remota");
            return new LicenseValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Error en validación remota: {ex.Message}",
                ValidationMode = "REMOTE"
            };
        }
    }

    /// <summary>
    /// En Cloud, puede entrar en fallback offline si pierde conectividad.
    /// </summary>
    public bool ShouldEnterOfflineFallback(TimeSpan timeSinceLastValidation, int gracePeriodDays)
    {
        return timeSinceLastValidation.TotalDays > gracePeriodDays;
    }
}

/// <summary>
/// Respuesta del servidor remoto de validación.
/// </summary>
public record RemoteValidationResponse
{
    public bool IsValid { get; init; }
    public string? RejectReason { get; init; }
    public int RemainingGraceDays { get; init; }
    public DateTime ValidatedAt { get; init; }
    public string? RevocationStatus { get; init; } // "ACTIVE", "REVOKED", "SUSPENDED"
}

/// <summary>
/// Estrategia HYBRID para Network: Local-first con fallback remoto.
/// </summary>
public sealed class HybridValidationStrategy : IDeploymentValidationStrategy
{
    private readonly LocalValidationStrategy _localStrategy;
    private readonly RemoteValidationStrategy? _remoteStrategy;
    private readonly ILogger _logger;

    public HybridValidationStrategy(
        LicenseSecurityProvider securityProvider,
        string? remoteEndpoint,
        ILogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _localStrategy = new LocalValidationStrategy(securityProvider, logger);
        
        if (!string.IsNullOrEmpty(remoteEndpoint))
        {
            _remoteStrategy = new RemoteValidationStrategy(remoteEndpoint, logger);
        }
    }

    /// <summary>
    /// Intenta validación local primero (offline-first).
    /// Si falla y hay conectividad remota, intenta validación remota.
    /// </summary>
    public async Task<LicenseValidationResult> ValidateLicenseAsync(
        LicenseFilePayload payload,
        string signature,
        CancellationToken cancellationToken = default)
    {
        _logger.Information("=== HYBRID VALIDATION (Network Mode) ===");

        // Intento 1: Validación local
        var localResult = await _localStrategy.ValidateLicenseAsync(payload, signature, cancellationToken);

        if (localResult.IsValid)
        {
            _logger.Information("Licencia validada localmente en modo Network");
            return localResult;
        }

        // Intento 2: Validación remota si disponible
        if (_remoteStrategy != null)
        {
            _logger.Information("Validación local falló, intentando remota...");
            var remoteResult = await _remoteStrategy.ValidateLicenseAsync(payload, signature, cancellationToken);
            return remoteResult;
        }

        // Sin validación remota disponible
        _logger.Error("Validación híbrida falló: sin validación remota disponible");
        return localResult;
    }

    public bool ShouldEnterOfflineFallback(TimeSpan timeSinceLastValidation, int gracePeriodDays)
    {
        return timeSinceLastValidation.TotalDays > gracePeriodDays;
    }
}
