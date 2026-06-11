namespace OS.Infrastructure.Health;

public enum HealthStatusLevel
{
    Healthy,
    Warning,
    Critical
}

public sealed class HealthStatus
{
    public HealthStatusLevel OverallStatus { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime CheckedAt { get; set; }
    public IReadOnlyList<HealthCheckResult> ServiceResults { get; set; } = Array.Empty<HealthCheckResult>();
    public bool IsHealthy => OverallStatus == HealthStatusLevel.Healthy;
}
