using OS.Application.Interfaces;
using OS.Domain.Interfaces;
using OS.Infrastructure.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace OS.Infrastructure.Security;

public sealed class ReadOnlyModeService : IReadOnlyModeService
{
    private readonly IRuntimeAccessPolicy _runtimeAccessPolicy;
    private readonly IDeploymentModeService _deploymentModeService;
    private readonly IServiceProvider _serviceProvider;

    public ReadOnlyModeService(
        IRuntimeAccessPolicy runtimeAccessPolicy,
        IDeploymentModeService deploymentModeService,
        IServiceProvider serviceProvider)
    {
        _runtimeAccessPolicy = runtimeAccessPolicy;
        _deploymentModeService = deploymentModeService;
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
    }

    public bool IsReadOnlyMode => 
        // CANONICAL: Demo mode enforces read-only
        _deploymentModeService.CurrentLicenseMode == LicenseMode.Demo ||
        // LEGACY: Runtime policy or capabilities-based (backward compat)
        _runtimeAccessPolicy.IsReadOnly || !_deploymentModeService.Capabilities.AllowsWriteOperations;

    public bool IsDemoMode => 
        // CANONICAL: Check new license mode property
        _deploymentModeService.CurrentLicenseMode == LicenseMode.Demo ||
        // LEGACY: Fallback to old model (backward compat)
        _deploymentModeService.IsDemo;

    public bool RequiresLicense => 
        // CANONICAL: License required only if not Developer or Demo
        _deploymentModeService.CurrentLicenseMode == LicenseMode.Commercial ||
        // LEGACY: Fallback
        _deploymentModeService.Capabilities.RequiresLicense;

    public string Reason
    {
        get
        {
            // CANONICAL: Check new license mode
            if (_deploymentModeService.CurrentLicenseMode == LicenseMode.Demo)
            {
                return "DEMO Mode: Write operations are not permitted in demonstration mode.";
            }

            // LEGACY: Fallback to old model for backward compatibility
            if (_deploymentModeService.IsDemo)
            {
                return "Demo mode (legacy): Write operations are not permitted in demonstration mode.";
            }

            if (!_deploymentModeService.Capabilities.AllowsWriteOperations)
            {
                return $"{_deploymentModeService.CurrentMode} (legacy): Write operations are not permitted in this deployment mode.";
            }
            
            return _runtimeAccessPolicy.Reason;
        }
    }

    public event EventHandler? StateChanged;

    public void Refresh()
    {
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Logs a write operation blocked by deployment mode capabilities.
    /// </summary>
    public async Task LogWriteBlockedAsync(string operationType, string? details = null)
    {
        if (!_deploymentModeService.Capabilities.AllowsWriteOperations)
        {
            // CANONICAL: Log current license mode if available
            var modeInfo = _deploymentModeService.CurrentLicenseMode != LicenseMode.Unknown
                ? $"License={_deploymentModeService.CurrentLicenseMode}"
                : $"Mode={_deploymentModeService.CurrentMode}";

            Log.Warning("Write operation blocked: {OperationType} - {Details} ({ModeInfo})", 
                operationType, details ?? "No details", modeInfo);

            try
            {
                var auditService = _serviceProvider.GetService<OS.Application.Interfaces.IAuditService>();
                if (auditService != null)
                {
                    var auditDetails = $"Operation: {operationType}. Details: {details ?? "No details"}. {modeInfo}";
                    await auditService.LogInfoAsync(
                        "DEPLOYMENT_MODE",
                        "WRITE_BLOCKED",
                        auditDetails);
                }
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "No se pudo registrar operación bloqueada en auditoría");
            }
        }
    }
}
