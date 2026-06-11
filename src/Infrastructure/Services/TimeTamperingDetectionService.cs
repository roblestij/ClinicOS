using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using OS.Core.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;
using Serilog;

namespace OS.Infrastructure.Services;

/// <summary>
/// Implements clock tampering detection and persistent storage of last trusted run.
/// Stores encrypted timestamp in license directory to prevent user manipulation.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class TimeTamperingDetectionService : ITimeTamperingDetectionService
{
    private const int ClockSkewGraceMinutesValue = 10; // Allow 10 minutes of skew for NTP
    private const string StateSuffix = ".trusted";
    private readonly string _licenseDirectory;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false,
        Converters = { new JsonStringEnumConverter() }
    };

    public int ClockSkewGraceMinutes => ClockSkewGraceMinutesValue;

    public TimeTamperingDetectionService(string licenseDirectory)
    {
        _licenseDirectory = licenseDirectory ?? throw new ArgumentNullException(nameof(licenseDirectory));
        Directory.CreateDirectory(_licenseDirectory);
    }

    /// <summary>
    /// Detects if the system clock has been tampered with (set to an earlier time).
    /// </summary>
    public bool DetectTampering(LicenseInfo license)
    {
        if (license == null)
            return false;

        var lastTrusted = GetLastTrustedRun(license);
        if (!lastTrusted.HasValue)
            return false; // First run, nothing to compare

        var now = DateTime.UtcNow;
        var graceThreshold = TimeSpan.FromMinutes(ClockSkewGraceMinutes);

        // If current time is significantly earlier than last trusted time, it's tampering
        if (now.Add(graceThreshold) < lastTrusted.Value)
        {
            Log.Warning(
                "Clock tampering detected: now={Now}, lastTrusted={LastTrusted}, discrepancy={Discrepancy}",
                now, lastTrusted.Value, lastTrusted.Value - now);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Updates the last trusted run timestamp in encrypted persistent storage.
    /// Protects against tampering by storing in encrypted format.
    /// </summary>
    public async Task UpdateLastTrustedRunAsync(LicenseInfo license)
    {
        if (license == null)
            return;

        try
        {
            var now = DateTime.UtcNow;
            // Always move forward in time; never go backwards
            var trustedTime = license.LastTrustedRunUtc > now ? license.LastTrustedRunUtc : now;

            var state = new TrustedRunState
            {
                LastTrustedRunUtc = trustedTime,
                LicenseId = license.LicenseId,
                UpdatedAtUtc = now
            };

            var json = JsonSerializer.Serialize(state, _jsonOptions);
            var plainBytes = Encoding.UTF8.GetBytes(json);

            // Encrypt with DPAPI (machine-local protection)
            var protectedBytes = ProtectedData.Protect(plainBytes, null, DataProtectionScope.LocalMachine);

            var stateFilePath = GetStateFilePath(license.LicenseId);
            await File.WriteAllBytesAsync(stateFilePath, protectedBytes);

            Log.Debug("Updated trusted run timestamp for license {LicenseId}: {TrustedTime}",
                license.LicenseId, trustedTime);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to update last trusted run for license {LicenseId}",
                license.LicenseId);
            // Don't throw - allow graceful degradation
        }
    }

    /// <summary>
    /// Gets the last known trusted run time from encrypted persistent storage.
    /// </summary>
    public DateTime? GetLastTrustedRun(LicenseInfo license)
    {
        if (license == null)
            return null;

        var stateFilePath = GetStateFilePath(license.LicenseId);
        if (!File.Exists(stateFilePath))
            return null;

        try
        {
            var protectedBytes = File.ReadAllBytes(stateFilePath);
            var plainBytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.LocalMachine);
            var json = Encoding.UTF8.GetString(plainBytes);
            var state = JsonSerializer.Deserialize<TrustedRunState>(json, _jsonOptions);

            // Validate that the stored license ID matches
            if (state?.LicenseId != license.LicenseId)
            {
                Log.Warning("License ID mismatch in trusted run state; possible tampering");
                return DateTime.UtcNow.AddYears(100); // Return far-future date to trigger tampering
            }

            return state?.LastTrustedRunUtc;
        }
        catch (CryptographicException ex)
        {
            Log.Warning(ex, "Failed to decrypt trusted run state; assuming clock tampering");
            // Return far-future date to force tampering detection
            return DateTime.UtcNow.AddYears(100);
        }
        catch (JsonException ex)
        {
            Log.Warning(ex, "Trusted run state is corrupted; assuming clock tampering");
            return DateTime.UtcNow.AddYears(100);
        }
        catch (IOException ex)
        {
            Log.Warning(ex, "Cannot read trusted run state file; assuming clock tampering");
            return DateTime.UtcNow.AddYears(100);
        }
    }

    private string GetStateFilePath(string licenseId)
    {
        var safeId = licenseId.Replace(Path.DirectorySeparatorChar, '_');
        return Path.Combine(_licenseDirectory, $"{safeId}{StateSuffix}");
    }

    /// <summary>
    /// Internal structure for storing trusted run state.
    /// </summary>
    private sealed class TrustedRunState
    {
        [JsonPropertyName("licenseId")]
        public string LicenseId { get; set; } = string.Empty;

        [JsonPropertyName("lastTrustedRunUtc")]
        public DateTime LastTrustedRunUtc { get; set; }

        [JsonPropertyName("updatedAtUtc")]
        public DateTime UpdatedAtUtc { get; set; }
    }
}
