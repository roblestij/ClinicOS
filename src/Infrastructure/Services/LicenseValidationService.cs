using System.Security.Cryptography.X509Certificates;
using System.Net.Http;
using System.Net.Http.Json;
using System.Net.Security;
using Microsoft.Extensions.Logging;
using OS.Application.Interfaces;
using OS.Domain.Interfaces;
using OS.Infrastructure.Security;
using ApplicationAudit = OS.Application.Interfaces.IAuditService;

namespace OS.Infrastructure.Services;

/// <summary>
/// Implementación del servicio de validación de licencia para comunicación LAN con servidor.
/// Implementa revalidación periódica, certificate pinning y bloqueo backend.
/// </summary>
public class LicenseValidationService : ILicenseValidationService
{
    private readonly ILicenseService _licenseService;
    private readonly ApplicationAudit _auditService;
    private readonly ILogger<LicenseValidationService> _logger;
    private readonly IHardwareIdentifier _hardwareIdentifier;
    private readonly HttpClient _httpClient;
    
    private DateTime? _lastValidServerCheck;
    private Domain.Enums.LicenseStatus _currentStatus = Domain.Enums.LicenseStatus.Missing;
    private bool _isDegradedMode = false;

    public DateTime? LastValidServerCheck => _lastValidServerCheck;
    
    public LicenseValidationService(
        ILicenseService licenseService,
        ApplicationAudit auditService,
        ILogger<LicenseValidationService> logger,
        IHardwareIdentifier hardwareIdentifier)
    {
        _licenseService = licenseService ?? throw new ArgumentNullException(nameof(licenseService));
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _hardwareIdentifier = hardwareIdentifier ?? throw new ArgumentNullException(nameof(hardwareIdentifier));
        
        // Configurar HttpClient con validación de certificado personalizada
        _httpClient = new HttpClient(new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = ValidateServerCertificate
        });
        
        _httpClient.Timeout = TimeSpan.FromSeconds(30);
    }

    /// <summary>
    /// Valida la licencia contra el servidor de licencias.
    /// </summary>
    public async Task<bool> ValidateWithServerAsync(string serverUrl, string expectedThumbprint)
    {
        try
        {
            // Validar que la URL sea HTTPS
            if (!serverUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogError("Intento de conexión sin TLS: {ServerUrl}", serverUrl);
                await _auditService.LogCriticalAsync(
                    "SECURITY",
                    "TLS_CONNECTION_ATTEMPT_FAILED",
                    $"Intento de conexión sin TLS bloqueado: {serverUrl}",
                    null);
                return false;
            }

            // Obtener información de la licencia actual
            var licenseInfo = await _licenseService.ValidateCurrentMachineAsync();
            if (licenseInfo == null || licenseInfo.Status != Domain.Enums.LicenseStatus.Active)
            {
                _logger.LogWarning("No hay licencia válida para validar con el servidor");
                return false;
            }

            // Obtener HWID actual
            var hwid = await _hardwareIdentifier.GetHardwareIdAsync();
            var hwidHash = hwid.CombinedHash;

            // Construir solicitud de validación
            var validationRequest = new
            {
                LicenseId = licenseInfo.LicenseId,
                HwidHash = hwidHash,
                Timestamp = DateTime.UtcNow
            };

            // Enviar solicitud al servidor
            var response = await _httpClient.PostAsJsonAsync(
                $"{serverUrl}/api/license/validate",
                validationRequest);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Error al validar licencia con servidor: {StatusCode}", response.StatusCode);
                return false;
            }

            // Procesar respuesta
            var validationResult = await response.Content.ReadFromJsonAsync<LicenseValidationResponse>();
            if (validationResult == null)
            {
                _logger.LogError("Respuesta inválida del servidor de licencias");
                return false;
            }

            // Validar respuesta del servidor
            if (!validationResult.IsValid)
            {
                _logger.LogWarning("Licencia invalidada por el servidor: {Reason}", validationResult.Reason);
                _currentStatus = Domain.Enums.LicenseStatus.Expired;
                return false;
            }

            // Actualizar estado
            _lastValidServerCheck = DateTime.UtcNow;
            _currentStatus = Domain.Enums.LicenseStatus.Active;
            _isDegradedMode = false;

            await _auditService.LogInfoAsync(
                "LICENSE",
                "SERVER_VALIDATION_SUCCESS",
                "Licencia validada exitosamente con servidor",
                null);

            return true;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error de conexión al servidor de licencias");
            await _auditService.LogWarningAsync(
                "LICENSE",
                "SERVER_CONNECTION_FAILED",
                $"Error de conexión: {ex.Message}",
                null);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al validar licencia con servidor");
            await _auditService.LogErrorAsync(
                "LICENSE",
                "VALIDATION_ERROR",
                $"Error inesperado: {ex.Message}",
                null);
            return false;
        }
    }

    /// <summary>
    /// Callback de validación de certificado personalizado para certificate pinning.
    /// </summary>
    private bool ValidateServerCertificate(
        HttpRequestMessage request,
        X509Certificate2? certificate,
        X509Chain? chain,
        SslPolicyErrors sslPolicyErrors)
    {
        // Rechazar si hay errores SSL básicos
        if (sslPolicyErrors != SslPolicyErrors.None)
        {
            _logger.LogError("Error SSL: {SslPolicyErrors}", sslPolicyErrors);
            return false;
        }

        // Rechazar si no hay certificado
        if (certificate == null)
        {
            _logger.LogError("Certificado no proporcionado por el servidor");
            return false;
        }

        // Validar cadena de certificación
        if (chain != null)
        {
            chain.ChainPolicy.RevocationMode = X509RevocationMode.Online;
            chain.ChainPolicy.VerificationFlags = X509VerificationFlags.NoFlag;

            if (!chain.Build(certificate))
            {
                _logger.LogError("Cadena de certificación inválida");
                return false;
            }
        }

        // Certificate pinning: Validar thumbprint
        var thumbprint = certificate.Thumbprint?.Replace(":", "").ToUpperInvariant();
        var expectedThumbprint = GetExpectedThumbprintFromConfig();

        if (!string.Equals(thumbprint, expectedThumbprint, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogError(
                "Certificate thumbprint mismatch. Expected: {Expected}, Got: {Actual}",
                expectedThumbprint,
                thumbprint);
            
            _ = _auditService.LogCriticalAsync(
                "SECURITY",
                "CERTIFICATE_PINNING_FAILED",
                $"Thumbprint mismatch. Esperado: {expectedThumbprint}, Recibido: {thumbprint}",
                null);
            
            return false;
        }

        return true;
    }

    /// <summary>
    /// Obtiene el thumbprint esperado del certificado desde configuración.
    /// </summary>
    private string GetExpectedThumbprintFromConfig()
    {
        // Leer desde configuración segura (variable de entorno)
        return Environment.GetEnvironmentVariable("CLINICOS_SERVER_CERT_THUMBPRINT") 
               ?? string.Empty;
    }

    /// <summary>
    /// Verifica si la licencia necesita revalidación.
    /// </summary>
    public bool NeedsRevalidation(int revalidationIntervalHours = 24)
    {
        if (_lastValidServerCheck == null)
            return true;

        var timeSinceLastCheck = DateTime.UtcNow - _lastValidServerCheck.Value;
        return timeSinceLastCheck.TotalHours >= revalidationIntervalHours;
    }

    /// <summary>
    /// Fuerza una revalidación inmediata.
    /// </summary>
    public async Task ForceRevalidationAsync(string serverUrl, string expectedThumbprint)
    {
        await ValidateWithServerAsync(serverUrl, expectedThumbprint);
    }

    /// <summary>
    /// Obtiene el estado actual de la licencia.
    /// </summary>
    public Domain.Enums.LicenseStatus GetCurrentStatus()
    {
        if (_isDegradedMode)
            return Domain.Enums.LicenseStatus.Degraded;

        return _currentStatus;
    }

    /// <summary>
    /// Verifica si se puede realizar operaciones de escritura (offline-first: licencia local es autoritativa).
    /// La revalidación LAN puede degradar el modo vía <see cref="SetDegradedMode"/>.
    /// </summary>
    public bool CanWrite()
    {
        if (_isDegradedMode)
            return false;

        return _licenseService.Current.CanWrite;
    }

    /// <summary>
    /// Establece el estado de degradación (modo offline).
    /// </summary>
    public void SetDegradedMode(bool isDegraded)
    {
        _isDegradedMode = isDegraded;
        
        if (isDegraded)
        {
            _logger.LogWarning("Modo degradado activado (sin conexión al servidor)");
            _ = _auditService.LogWarningAsync(
                "LICENSE",
                "DEGRADED_MODE_ACTIVATED",
                "Modo degradado activado por falta de conexión al servidor",
                null);
        }
        else
        {
            _logger.LogInformation("Modo degradado desactivado");
            _ = _auditService.LogInfoAsync(
                "LICENSE",
                "DEGRADED_MODE_DEACTIVATED",
                "Modo degradado desactivado",
                null);
        }
    }

    /// <summary>
    /// Libera recursos.
    /// </summary>
    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}

/// <summary>
/// Respuesta de validación del servidor de licencias.
/// </summary>
internal class LicenseValidationResponse
{
    public bool IsValid { get; set; }
    public string? Reason { get; set; }
    public DateTime? ExpirationDate { get; set; }
}
