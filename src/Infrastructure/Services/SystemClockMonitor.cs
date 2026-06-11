using System.Runtime.Versioning;
using OS.Core.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Enums;
using OS.Domain.Interfaces;
using OS.Application.Interfaces;
using Serilog;

namespace OS.Infrastructure.Services;

/// <summary>
/// Singleton service that monitors license lifecycle and enforces expiry/grace rules.
/// - Evaluates DateTime.Now against ExpiryDate and GraceDate
/// - Applies Read-Only mode during grace period
/// - Applies absolute lockdown when grace period expires
/// - Detects and handles clock tampering
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class SystemClockMonitor : ISystemClockMonitor
{
    private readonly ILicenseService _licenseService;
    private readonly ITimeTamperingDetectionService _tamperingDetection;
    private readonly IReadOnlyModeService _readOnlyMode;
    private LicenseExpiryState _currentState = LicenseExpiryState.Unknown;
    private string _stateReason = "Not initialized";
    private bool _isInLockdown;
    private CancellationTokenSource? _monitoringCts;
    private Task? _monitoringTask;

    public event EventHandler<LicenseExpiryStateChangedEventArgs>? ExpiryStateChanged;
    public event EventHandler<ClockTamperingDetectedEventArgs>? ClockTamperingDetected;
    public event EventHandler<LockdownInitiatedEventArgs>? LockdownInitiated;

    public SystemClockMonitor(
        ILicenseService licenseService,
        ITimeTamperingDetectionService tamperingDetection,
        IReadOnlyModeService readOnlyMode)
    {
        _licenseService = licenseService ?? throw new ArgumentNullException(nameof(licenseService));
        _tamperingDetection = tamperingDetection ?? throw new ArgumentNullException(nameof(tamperingDetection));
        _readOnlyMode = readOnlyMode ?? throw new ArgumentNullException(nameof(readOnlyMode));
    }

    public LicenseExpiryState CurrentExpiryState => _currentState;
    public string StateReason => _stateReason;
    public bool IsInLockdown => _isInLockdown;
    public TimeSpan? RemainingGraceTime
    {
        get
        {
            var license = _licenseService.Current;
            if (!license.ExpiresAtUtc.HasValue || _currentState != LicenseExpiryState.InGrace)
                return null;

            // Grace period is typically 30 days after expiry
            const int GracePeriodDays = 30;
            var graceEnd = license.ExpiresAtUtc.Value.AddDays(GracePeriodDays);
            var remaining = graceEnd - DateTime.UtcNow;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }
    }

    /// <summary>
    /// Initializes the monitor and starts continuous lifecycle monitoring.
    /// </summary>
    public async Task InitializeAsync()
    {
        try
        {
            Log.Information("Initializing SystemClockMonitor");

            // Perform initial state evaluation
            await EvaluateLicenseStateAsync(_licenseService.Current);

            // Start continuous monitoring background task
            _monitoringCts = new CancellationTokenSource();
            _monitoringTask = MonitoringLoopAsync(_monitoringCts.Token);

            Log.Information("SystemClockMonitor initialized. Current state: {State}", _currentState);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error initializing SystemClockMonitor");
            throw;
        }
    }

    /// <summary>
    /// Stops the monitor and performs cleanup.
    /// </summary>
    public void Stop()
    {
        _monitoringCts?.Cancel();
        _monitoringTask?.Wait(TimeSpan.FromSeconds(5));
        _monitoringCts?.Dispose();
        Log.Information("SystemClockMonitor stopped");
    }

    /// <summary>
    /// Continuous monitoring loop that periodically evaluates license state.
    /// Runs every minute or on state change.
    /// </summary>
    private async Task MonitoringLoopAsync(CancellationToken cancellationToken)
    {
        const int CheckIntervalSeconds = 60; // Check every minute
        
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                // Evaluate current state
                await EvaluateLicenseStateAsync(_licenseService.Current);

                // Wait before next check
                await Task.Delay(TimeSpan.FromSeconds(CheckIntervalSeconds), cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error in SystemClockMonitor.MonitoringLoop");
                // Continue monitoring despite errors
            }
        }
    }

    /// <summary>
    /// Evaluates the current license state and applies appropriate enforcement rules.
    /// </summary>
    private async Task EvaluateLicenseStateAsync(LicenseInfo license)
    {
        if (license == null || license.Status == LicenseStatus.Missing)
        {
            UpdateState(LicenseExpiryState.Unknown, "No valid license");
            return;
        }

        // First: Detect clock tampering
        if (_tamperingDetection.DetectTampering(license))
        {
            HandleClockTampering(license);
            return;
        }

        // Evaluate expiry state
        var now = DateTime.UtcNow;
        var expiryDate = license.ExpiresAtUtc;

        if (!expiryDate.HasValue)
        {
            UpdateState(LicenseExpiryState.Active, "License has no expiry date (unlimited)");
            return;
        }

        const int GracePeriodDays = 30;
        var graceEndDate = expiryDate.Value.AddDays(GracePeriodDays);

        if (now <= expiryDate.Value)
        {
            // License is still valid
            UpdateState(LicenseExpiryState.Active, $"License valid until {expiryDate:yyyy-MM-dd HH:mm:ss}");
        }
        else if (now <= graceEndDate)
        {
            // License expired but within grace period - Read-Only mode
            var graceRemaining = graceEndDate - now;
            UpdateState(LicenseExpiryState.InGrace,
                $"In grace period. Remaining: {graceRemaining.Days} days, {graceRemaining.Hours} hours");
            
            // Enforce read-only mode
            await EnforceReadOnlyModeAsync(license);
        }
        else
        {
            // Grace period exceeded - Absolute lockdown
            UpdateState(LicenseExpiryState.Expired, "License expired and grace period exceeded");
            await EnforceLockdownAsync(license);
        }
    }

    /// <summary>
    /// Enforces read-only mode during grace period.
    /// </summary>
    private async Task EnforceReadOnlyModeAsync(LicenseInfo license)
    {
        if (_readOnlyMode.IsReadOnlyMode)
            return; // Already in read-only mode

        Log.Warning("License grace period active. Enforcing read-only mode.");
        
        // Update license state to reflect read-only enforcement
        license.StatusReason = "License expired - grace period active (read-only)";
        
        // Update persistent state
        await _tamperingDetection.UpdateLastTrustedRunAsync(license);
    }

    /// <summary>
    /// Enforces absolute lockdown when grace period expires.
    /// </summary>
    private async Task EnforceLockdownAsync(LicenseInfo license)
    {
        if (_isInLockdown)
            return; // Already locked down

        _isInLockdown = true;
        Log.Error("License grace period exceeded. Initiating system lockdown.");

        // Raise lockdown event
        LockdownInitiated?.Invoke(this, new LockdownInitiatedEventArgs
        {
            Reason = "License expired - grace period exceeded",
            License = license
        });

        // Update persistent state
        license.Status = LicenseStatus.Expired;
        license.StatusReason = "License expired and grace period exceeded (LOCKDOWN)";
        await _tamperingDetection.UpdateLastTrustedRunAsync(license);
    }

    /// <summary>
    /// Handles detection of clock tampering.
    /// </summary>
    private void HandleClockTampering(LicenseInfo license)
    {
        var lastTrusted = _tamperingDetection.GetLastTrustedRun(license);
        if (!lastTrusted.HasValue)
            return;

        var now = DateTime.UtcNow;
        var discrepancy = lastTrusted.Value - now;

        Log.Fatal("SECURITY: Clock tampering detected! Expected minimum: {LastTrusted}, Actual: {Now}, Discrepancy: {Discrepancy}",
            lastTrusted, now, discrepancy);

        // Raise tampering event
        ClockTamperingDetected?.Invoke(this, new ClockTamperingDetectedEventArgs
        {
            ExpectedMinimumTime = lastTrusted.Value,
            ActualTime = now,
            Discrepancy = discrepancy
        });

        // Mark license as tampered
        license.IsClockTampered = true;
        license.Status = LicenseStatus.Revoked;
        license.StatusReason = "Security incident: Clock tampering detected";

        // Trigger immediate lockdown
        _isInLockdown = true;
        UpdateState(LicenseExpiryState.Expired, "Clock tampering detected - system locked");
    }

    /// <summary>
    /// Updates the current state and fires event if state changed.
    /// </summary>
    private void UpdateState(LicenseExpiryState newState, string reason)
    {
        if (_currentState == newState && _stateReason == reason)
            return; // No change

        var previousState = _currentState;
        _currentState = newState;
        _stateReason = reason;

        Log.Information("License expiry state changed: {PreviousState} -> {CurrentState}. Reason: {Reason}",
            previousState, newState, reason);

        ExpiryStateChanged?.Invoke(this, new LicenseExpiryStateChangedEventArgs
        {
            PreviousState = previousState,
            CurrentState = newState,
            Details = reason
        });
    }
}
