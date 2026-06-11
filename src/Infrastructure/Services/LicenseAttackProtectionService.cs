using Microsoft.Extensions.Logging;
using OS.Application.Interfaces;
using OS.Domain.Interfaces;
using OS.Infrastructure.Security;
using ApplicationAudit = OS.Application.Interfaces.IAuditService;

namespace OS.Infrastructure.Services;

/// <summary>
/// Servicio de protección contra ataques de licencia.
/// Implementa BLOQUE 6 - Manejo de ataques.
/// </summary>
public class LicenseAttackProtectionService
{
    private readonly ILicenseService _licenseService;
    private readonly ILicenseValidationService _licenseValidationService;
    private readonly IHardwareIdentifier _hardwareIdentifier;
    private readonly ApplicationAudit _auditService;
    private readonly ILogger<LicenseAttackProtectionService> _logger;

    public LicenseAttackProtectionService(
        ILicenseService licenseService,
        ILicenseValidationService licenseValidationService,
        IHardwareIdentifier hardwareIdentifier,
        ApplicationAudit auditService,
        ILogger<LicenseAttackProtectionService> logger)
    {
        _licenseService = licenseService ?? throw new ArgumentNullException(nameof(licenseService));
        _licenseValidationService = licenseValidationService ?? throw new ArgumentNullException(nameof(licenseValidationService));
        _hardwareIdentifier = hardwareIdentifier ?? throw new ArgumentNullException(nameof(hardwareIdentifier));
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Verifica si hay manipulación de fecha del sistema.
    /// </summary>
    public async Task<bool> DetectClockTamperingAsync()
    {
        try
        {
            var licenseInfo = _licenseService.Current;
            
            if (licenseInfo == null)
                return false;

            // Si la licencia está en estado ClockTampered, ya se detectó
            if (licenseInfo.Status == Domain.Enums.LicenseStatus.ClockTampered)
            {
                _logger.LogWarning("Licencia ya marcada como ClockTampered");
                return true;
            }

            // Validar fecha del sistema contra la fecha de emisión de la licencia
            var systemTime = DateTime.UtcNow;
            var licenseIssuedAt = licenseInfo.IssuedAtUtc;

            // Si la fecha del sistema es anterior a la fecha de emisión, hay manipulación
            if (systemTime < licenseIssuedAt)
            {
                _logger.LogError(
                    "Manipulación de fecha detectada: Sistema {SystemTime} < Emisión {IssuedAt}",
                    systemTime,
                    licenseIssuedAt);
                
                await _auditService.LogCriticalAsync(
                    "SECURITY",
                    "CLOCK_TAMPERING_DETECTED",
                    $"Manipulación de fecha del sistema detectada. Sistema: {systemTime}, Emisión: {licenseIssuedAt}",
                    null);

                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al detectar manipulación de fecha");
            return false;
        }
    }

    /// <summary>
    /// Verifica si hay intento de reuso de licencia en diferente HWID.
    /// </summary>
    public async Task<bool> DetectLicenseReuseAsync()
    {
        try
        {
            var licenseInfo = _licenseService.Current;
            
            if (licenseInfo == null)
                return false;

            // Obtener HWID actual
            var currentHwid = await _hardwareIdentifier.GetHardwareIdAsync();
            var currentHwidHash = currentHwid.CombinedHash;

            // Verificar si el HWID actual coincide con el de la licencia
            if (!string.Equals(currentHwidHash, licenseInfo.MachineFingerprintHash, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogError(
                    "Reuso de licencia detectado: HWID actual {CurrentHWID} != HWID licencia {LicenseHWID}",
                    currentHwidHash,
                    licenseInfo.MachineFingerprintHash);
                
                await _auditService.LogCriticalAsync(
                    "SECURITY",
                    "LICENSE_REUSE_DETECTED",
                    $"Intento de reuso de licencia detectado. HWID actual: {currentHwidHash}, HWID licencia: {licenseInfo.MachineFingerprintHash}",
                    null);

                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al detectar reuso de licencia");
            return false;
        }
    }

    /// <summary>
    /// Verifica si el sistema ha estado desconectado por tiempo prolongado.
    /// </summary>
    public bool DetectLongOfflinePeriod(int maxOfflineHours = 72)
    {
        try
        {
            var lastCheck = _licenseValidationService.LastValidServerCheck;
            
            if (lastCheck == null)
                return false;

            var offlineDuration = DateTime.UtcNow - lastCheck.Value;
            
            if (offlineDuration.TotalHours >= maxOfflineHours)
            {
                _logger.LogWarning(
                    "Desconexión prolongada detectada: {OfflineHours} horas",
                    offlineDuration.TotalHours);
                
                _ = _auditService.LogWarningAsync(
                    "LICENSE",
                    "LONG_OFFLINE_PERIOD_DETECTED",
                    $"Desconexión prolongada detectada: {offlineDuration.TotalHours:F2} horas",
                    null);

                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al detectar desconexión prolongada");
            return false;
        }
    }

    /// <summary>
    /// Ejecuta todas las verificaciones de protección contra ataques.
    /// </summary>
    public async Task<LicenseAttackProtectionResult> RunAllProtectionsAsync()
    {
        var result = new LicenseAttackProtectionResult();

        // Verificar manipulación de fecha
        result.ClockTamperingDetected = await DetectClockTamperingAsync();

        // Verificar reuso de licencia
        result.LicenseReuseDetected = await DetectLicenseReuseAsync();

        // Verificar desconexión prolongada
        result.LongOfflinePeriodDetected = DetectLongOfflinePeriod();

        // Si se detectó cualquier ataque, activar modo degradado
        if (result.HasAnyAttack())
        {
            _licenseValidationService.SetDegradedMode(true);
            result.DegradedModeActivated = true;
        }

        return result;
    }
}

/// <summary>
/// Resultado de verificación de protección contra ataques.
/// </summary>
public class LicenseAttackProtectionResult
{
    public bool ClockTamperingDetected { get; set; }
    public bool LicenseReuseDetected { get; set; }
    public bool LongOfflinePeriodDetected { get; set; }
    public bool DegradedModeActivated { get; set; }

    public bool HasAnyAttack()
    {
        return ClockTamperingDetected || LicenseReuseDetected || LongOfflinePeriodDetected;
    }

    public string GetSummary()
    {
        var attacks = new List<string>();
        
        if (ClockTamperingDetected)
            attacks.Add("Manipulación de fecha");
        
        if (LicenseReuseDetected)
            attacks.Add("Reuso de licencia");
        
        if (LongOfflinePeriodDetected)
            attacks.Add("Desconexión prolongada");

        if (DegradedModeActivated)
            attacks.Add("Modo degradado activado");

        return attacks.Count > 0 ? string.Join(", ", attacks) : "Sin ataques detectados";
    }
}
