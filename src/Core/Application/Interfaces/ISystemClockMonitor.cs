using OS.Domain.Entities;
using OS.Domain.Enums;

namespace OS.Core.Application.Interfaces;

/// <summary>
/// Singleton service that monitors license lifecycle and clock tampering.
/// Subscribes to license changes and evaluates expiry/grace periods.
/// Implements absolute lockdown on grace period expiration.
/// </summary>
public interface ISystemClockMonitor
{
    /// <summary>
    /// Initializes the monitor. Should be called once during application startup.
    /// Subscribes to license validation events and starts continuous monitoring.
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// Gets the current license expiry state (Active, InGrace, Expired).
    /// </summary>
    LicenseExpiryState CurrentExpiryState { get; }

    /// <summary>
    /// Gets the reason for the current state (e.g., "License valid", "In grace period", "License expired").
    /// </summary>
    string StateReason { get; }

    /// <summary>
    /// Gets whether the system is in absolute lockdown (grace period exceeded).
    /// </summary>
    bool IsInLockdown { get; }

    /// <summary>
    /// Gets the remaining time in the grace period, or null if not applicable.
    /// </summary>
    TimeSpan? RemainingGraceTime { get; }

    /// <summary>
    /// Event fired when the expiry state changes.
    /// </summary>
    event EventHandler<LicenseExpiryStateChangedEventArgs>? ExpiryStateChanged;

    /// <summary>
    /// Event fired when clock tampering is detected.
    /// </summary>
    event EventHandler<ClockTamperingDetectedEventArgs>? ClockTamperingDetected;

    /// <summary>
    /// Event fired when system enters lockdown.
    /// </summary>
    event EventHandler<LockdownInitiatedEventArgs>? LockdownInitiated;
}

/// <summary>
/// Event arguments for expiry state changes.
/// </summary>
public class LicenseExpiryStateChangedEventArgs : EventArgs
{
    public LicenseExpiryState PreviousState { get; init; }
    public LicenseExpiryState CurrentState { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public string? Details { get; init; }
}

/// <summary>
/// Event arguments for clock tampering detection.
/// </summary>
public class ClockTamperingDetectedEventArgs : EventArgs
{
    public DateTime ExpectedMinimumTime { get; init; }
    public DateTime ActualTime { get; init; }
    public TimeSpan Discrepancy { get; init; }
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Event arguments for lockdown initiation.
/// </summary>
public class LockdownInitiatedEventArgs : EventArgs
{
    public string Reason { get; init; } = string.Empty;
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
    public LicenseInfo? License { get; init; }
}
