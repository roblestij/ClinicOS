using Microsoft.Extensions.Logging;
using OS.Application.Interfaces;
using OS.Infrastructure.Background;
using ApplicationAudit = OS.Application.Interfaces.IAuditService;

namespace OS.Infrastructure.Services;

/// <summary>
/// Tarea de fondo para revalidación periódica de licencia.
/// Implementa BLOQUE 3 - Revalidación periódica.
/// </summary>
public class LicenseRevalidationJob
{
    private readonly ILicenseValidationService _licenseValidationService;
    private readonly ILogger<LicenseRevalidationJob> _logger;
    private readonly ApplicationAudit _auditService;

    public LicenseRevalidationJob(
        ILicenseValidationService licenseValidationService,
        ILogger<LicenseRevalidationJob> logger,
        ApplicationAudit auditService)
    {
        _licenseValidationService = licenseValidationService ?? throw new ArgumentNullException(nameof(licenseValidationService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
    }

    /// <summary>
    /// Ejecuta la revalidación de licencia.
    /// </summary>
    public async Task ExecuteRevalidationAsync(string serverUrl, string expectedThumbprint)
    {
        try
        {
            _logger.LogInformation("Iniciando revalidación de licencia");

            var isValid = await _licenseValidationService.ValidateWithServerAsync(serverUrl, expectedThumbprint);

            if (isValid)
            {
                _logger.LogInformation("Revalidación de licencia exitosa");
                await _auditService.LogInfoAsync(
                    "LICENSE",
                    "REVALIDATION_SUCCESS",
                    "Revalidación periódica de licencia completada exitosamente",
                    null);
            }
            else
            {
                _logger.LogWarning("Revalidación de licencia falló");
                
                var status = _licenseValidationService.GetCurrentStatus();
                
                // Si falla la validación, activar modo degradado
                _licenseValidationService.SetDegradedMode(true);
                
                await _auditService.LogWarningAsync(
                    "LICENSE",
                    "REVALIDATION_FAILED",
                    $"Revalidación periódica falló. Estado actual: {status}",
                    null);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error durante revalidación de licencia");
            
            // Activar modo degradado en caso de error
            _licenseValidationService.SetDegradedMode(true);
            
            await _auditService.LogErrorAsync(
                "LICENSE",
                "REVALIDATION_ERROR",
                $"Error durante revalidación: {ex.Message}",
                null);
        }
    }
}
