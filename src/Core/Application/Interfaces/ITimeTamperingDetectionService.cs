using OS.Domain.Entities;

namespace OS.Core.Application.Interfaces;

/// <summary>
/// Centralized service for detecting and handling clock tampering.
/// Persists the last trusted run time in encrypted storage.
/// </summary>
public interface ITimeTamperingDetectionService
{
    /// <summary>
    /// Detects if the system clock has been tampered with (set to an earlier time).
    /// </summary>
    /// <returns>True if tampering is detected, false otherwise.</returns>
    bool DetectTampering(LicenseInfo license);

    /// <summary>
    /// Updates the last trusted run timestamp in encrypted persistent storage.
    /// Should be called on graceful shutdown or periodically during execution.
    /// </summary>
    Task UpdateLastTrustedRunAsync(LicenseInfo license);

    /// <summary>
    /// Gets the last known trusted run time.
    /// </summary>
    /// <returns>DateTime of last trusted run, or null if never recorded.</returns>
    DateTime? GetLastTrustedRun(LicenseInfo license);

    /// <summary>
    /// Gets the grace minutes allowed for clock skew (e.g., NTP adjustments).
    /// </summary>
    int ClockSkewGraceMinutes { get; }
}
