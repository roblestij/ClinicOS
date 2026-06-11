namespace OS.Domain.Enums;

/// <summary>
/// Represents the current license expiry state.
/// </summary>
public enum LicenseExpiryState
{
    /// <summary>License is valid and active.</summary>
    Active = 0,

    /// <summary>License has expired but is within grace period (read-only mode).</summary>
    InGrace = 1,

    /// <summary>License has expired and grace period exceeded (absolute lockdown).</summary>
    Expired = 2,

    /// <summary>Unknown state (no license or indeterminate).</summary>
    Unknown = -1
}
