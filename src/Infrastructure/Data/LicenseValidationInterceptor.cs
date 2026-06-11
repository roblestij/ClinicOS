using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using OS.Application.Interfaces;
using OS.Infrastructure.Configuration;
using OS.Infrastructure.Security;
using ApplicationAudit = OS.Application.Interfaces.IAuditService;

namespace OS.Infrastructure.Data;

/// <summary>
/// Interceptor de Entity Framework para validar capacidades de escritura antes de operaciones de escritura.
/// Implementa bloqueo backend centralizado en DeploymentCapabilities.
/// </summary>
public class LicenseValidationInterceptor : SaveChangesInterceptor
{
    private readonly IDeploymentModeService _deploymentModeService;
    private readonly Func<ApplicationAudit> _auditServiceFactory;
    private readonly ILogger<LicenseValidationInterceptor> _logger;

    public LicenseValidationInterceptor(
        IDeploymentModeService deploymentModeService,
        Func<ApplicationAudit> auditServiceFactory,
        ILogger<LicenseValidationInterceptor> logger)
    {
        _deploymentModeService = deploymentModeService ?? throw new ArgumentNullException(nameof(deploymentModeService));
        _auditServiceFactory = auditServiceFactory ?? throw new ArgumentNullException(nameof(auditServiceFactory));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        // Validación síncrona antes de guardar cambios
        if (!CanPerformWriteOperation())
        {
            _logger.LogWarning("Intento de escritura bloqueado por DeploymentCapabilities");
            throw new InvalidOperationException(
                "Operación de escritura bloqueada: El modo de despliegue actual no permite modificaciones. " +
                $"Modo: {_deploymentModeService.CurrentMode}");
        }

        return base.SavingChanges(eventData, result);
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        // Validación asíncrona antes de guardar cambios
        if (!CanPerformWriteOperation())
        {
            _logger.LogWarning("Intento de escritura bloqueado por DeploymentCapabilities");
            await _auditService.LogCriticalAsync(
                "SECURITY",
                "WRITE_OPERATION_BLOCKED",
                $"Intento de escritura bloqueado. Modo: {_deploymentModeService.CurrentMode}",
                null);
            
            throw new InvalidOperationException(
                "Operación de escritura bloqueada: El modo de despliegue actual no permite modificaciones. " +
                $"Modo: {_deploymentModeService.CurrentMode}");
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    /// <summary>
    /// Verifica si se puede realizar operaciones de escritura usando DeploymentCapabilities.
    /// </summary>
    private bool CanPerformWriteOperation()
    {
        // Centralizar decisión en DeploymentCapabilities.AllowsWriteOperations
        if (!_deploymentModeService.Capabilities.AllowsWriteOperations)
        {
            _logger.LogWarning("DeploymentCapabilities no permite escritura. Modo: {Mode}", _deploymentModeService.CurrentMode);
            return false;
        }

        return true;
    }
}
