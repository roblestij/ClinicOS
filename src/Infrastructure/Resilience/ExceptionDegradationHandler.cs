using AuditServiceInterface = OS.Application.Interfaces.IAuditService;
using OS.Application.Interfaces;
using OS.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicOS.Resilience;

public interface IExceptionDegradationHandler
{
    Task HandleCriticalFailureAsync(Exception exception, string context, CancellationToken cancellationToken = default);
}

public sealed class ExceptionDegradationHandler : IExceptionDegradationHandler
{
    private readonly IServiceProvider _serviceProvider;
    private readonly RuntimeAccessPolicyFallback _runtimeAccessPolicy;
    private readonly IReadOnlyModeService _readOnlyModeService;

    public ExceptionDegradationHandler(
        IServiceProvider serviceProvider,
        RuntimeAccessPolicyFallback runtimeAccessPolicy,
        IReadOnlyModeService readOnlyModeService)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _runtimeAccessPolicy = runtimeAccessPolicy ?? throw new ArgumentNullException(nameof(runtimeAccessPolicy));
        _readOnlyModeService = readOnlyModeService ?? throw new ArgumentNullException(nameof(readOnlyModeService));
    }

    public async Task HandleCriticalFailureAsync(Exception exception, string context, CancellationToken cancellationToken = default)
    {
        if (exception == null)
            throw new ArgumentNullException(nameof(exception));

        var message = $"Falla crítica en {context}: {exception.Message}";
        _runtimeAccessPolicy.Degrade(message);
        _readOnlyModeService.Refresh();

        try
        {
            var auditService = _serviceProvider.GetService<AuditServiceInterface>();
            if (auditService != null)
            {
                await auditService.LogCriticalAsync(
                    "RESILIENCE",
                    "SERVICE_DEGRADED",
                    message,
                    "SYSTEM",
                    cancellationToken).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            // Si la auditoría falla durante una degradación crítica, no es catastrófico
            System.Diagnostics.Debug.WriteLine($"Advertencia: No se pudo registrar la degradación del servicio: {ex.Message}");
        }
    }
}
