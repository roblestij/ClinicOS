using Microsoft.Extensions.Configuration;
using OS.Application.Interfaces;

namespace OS.Infrastructure.Health;

public interface IHealthMonitorService
{
    Task StartAsync(CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
    Task<HealthStatus> GetCurrentHealthStatusAsync();
}

public sealed class HealthMonitorService : IHealthMonitorService, IAsyncDisposable
{
    private readonly IHealthCheckService _healthCheckService;
    private readonly IAuditService _auditService;
    private readonly IConfiguration _configuration;
    private readonly System.Timers.Timer _timer;
    private readonly SemaphoreSlim _runLock = new(1, 1);
    private HealthStatus _currentStatus = new()
    {
        OverallStatus = HealthStatusLevel.Healthy,
        Summary = "No health checks executed yet.",
        Message = "Waiting for first health check.",
        CheckedAt = DateTime.UtcNow,
        ServiceResults = Array.Empty<HealthCheckResult>()
    };
    private bool _isRunning;

    public HealthMonitorService(
        IHealthCheckService healthCheckService,
        IAuditService auditService,
        IConfiguration configuration)
    {
        _healthCheckService = healthCheckService ?? throw new ArgumentNullException(nameof(healthCheckService));
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));

        var intervalMinutes = _configuration.GetValue("HealthMonitor:IntervalMinutes", 5);
        if (intervalMinutes <= 0)
            intervalMinutes = 5;

        _timer = new System.Timers.Timer(TimeSpan.FromMinutes(intervalMinutes).TotalMilliseconds)
        {
            AutoReset = true,
            Enabled = false
        };
        _timer.Elapsed += async (_, _) => await RunHealthCheckAsync(CancellationToken.None).ConfigureAwait(false);
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_isRunning)
            return;

        await RunHealthCheckAsync(cancellationToken).ConfigureAwait(false);
        _timer.Start();
        _isRunning = true;

        await _auditService.LogInfoAsync(
            "HEALTH",
            "HEALTH_MONITOR_STARTED",
            "El monitoreo interno de salud ha comenzado.",
            null).ConfigureAwait(false);
    }

    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (!_isRunning)
            return Task.CompletedTask;

        _timer.Stop();
        _isRunning = false;

        return _auditService.LogInfoAsync(
            "HEALTH",
            "HEALTH_MONITOR_STOPPED",
            "El monitoreo interno de salud ha sido detenido.",
            null);
    }

    public Task<HealthStatus> GetCurrentHealthStatusAsync() => Task.FromResult(_currentStatus);

    private async Task RunHealthCheckAsync(CancellationToken cancellationToken)
    {
        if (!await _runLock.WaitAsync(0, cancellationToken).ConfigureAwait(false))
            return;

        try
        {
            var results = await _healthCheckService.CheckAllServicesAsync().ConfigureAwait(false);
            var overallStatus = DetermineOverallStatus(results);
            var summary = overallStatus switch
            {
                HealthStatusLevel.Healthy => "Todos los servicios críticos están operativos.",
                HealthStatusLevel.Warning => "Hay advertencias en uno o más servicios críticos.",
                HealthStatusLevel.Critical => "Uno o más servicios críticos no están disponibles.",
                _ => "Estado de salud no disponible."
            };

            var previousStatus = _currentStatus.OverallStatus;
            _currentStatus = new HealthStatus
            {
                OverallStatus = overallStatus,
                Summary = summary,
                Message = results.FirstOrDefault(r => r.HealthStatus != HealthStatusLevel.Healthy)?.ErrorMessage ?? summary,
                CheckedAt = DateTime.UtcNow,
                ServiceResults = results
            };

            if (overallStatus == HealthStatusLevel.Critical)
            {
                await _auditService.LogErrorAsync(
                    "HEALTH",
                    "HEALTH_CRITICAL",
                    $"Monitoreo interno detectó estado crítico: {summary}",
                    null,
                    null).ConfigureAwait(false);
            }
            else if (previousStatus != overallStatus)
            {
                await _auditService.LogInfoAsync(
                    "HEALTH",
                    "HEALTH_STATUS_CHANGED",
                    $"El estado de salud cambió a {overallStatus}.",
                    null).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            await _auditService.LogErrorAsync(
                "HEALTH",
                "HEALTH_MONITOR_ERROR",
                $"Error ejecutando el monitoreo de salud: {ex.Message}",
                null,
                ex).ConfigureAwait(false);
        }
        finally
        {
            _runLock.Release();
        }
    }

    private static HealthStatusLevel DetermineOverallStatus(IEnumerable<HealthCheckResult> results)
    {
        if (results.Any(r => r.HealthStatus == HealthStatusLevel.Critical || (!r.IsHealthy && r.HealthStatus == default)))
            return HealthStatusLevel.Critical;

        if (results.Any(r => r.HealthStatus == HealthStatusLevel.Warning))
            return HealthStatusLevel.Warning;

        return HealthStatusLevel.Healthy;
    }

    public async ValueTask DisposeAsync()
    {
        _timer.Dispose();
        _runLock.Dispose();
        await Task.CompletedTask;
    }
}
