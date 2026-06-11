using System;

namespace OS.Presentation.Services;

/// <summary>
/// Service interface for managing the privacy shield overlay.
/// </summary>
public interface IPrivacyShieldService
{
    /// <summary>
    /// Starts the privacy shield timer based on the configured inactivity timeout.
    /// </summary>
    /// <param name="inactivityThreshold">The full inactivity timeout duration.</param>
    void Start(TimeSpan inactivityThreshold);

    /// <summary>
    /// Stops any running privacy shield timer and hides the overlay if active.
    /// </summary>
    void Stop();

    /// <summary>
    /// Resets the activity timestamp (should be called on any user interaction).
    /// </summary>
    void ResetActivity();

    /// <summary>
    /// Event raised when the shield becomes visible.
    /// </summary>
    event EventHandler? ShieldActivated;

    /// <summary>
    /// Event raised when the shield is hidden.
    /// </summary>
    event EventHandler? ShieldDeactivated;
}
