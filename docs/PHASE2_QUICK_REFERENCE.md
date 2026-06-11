# Referencia Rápida - Clases Generadas (Fase 2)

## 1️⃣ LicenseExpiryState Enum

**Ubicación:** `src/Core/Domain/Enums/LicenseExpiryState.cs`

```csharp
public enum LicenseExpiryState
{
    Active = 0,      // License is valid and active
    InGrace = 1,     // License expired but in grace period (read-only)
    Expired = 2,     // Lockdown - grace period exceeded
    Unknown = -1     // No license or indeterminate
}
```

---

## 2️⃣ ISystemClockMonitor Interface

**Ubicación:** `src/Core/Application/Interfaces/ISystemClockMonitor.cs`

### Propiedades

```csharp
public interface ISystemClockMonitor
{
    /// Current expiry state (Active, InGrace, Expired, Unknown)
    LicenseExpiryState CurrentExpiryState { get; }

    /// Descriptive reason for current state
    string StateReason { get; }

    /// Is system in absolute lockdown
    bool IsInLockdown { get; }

    /// Remaining time in grace period, or null
    TimeSpan? RemainingGraceTime { get; }
}
```

### Métodos

```csharp
    /// Initialize monitor and start background monitoring
    Task InitializeAsync();
```

### Eventos

```csharp
    /// Fired when license expiry state changes (Active→InGrace, InGrace→Expired, etc.)
    event EventHandler<LicenseExpiryStateChangedEventArgs>? ExpiryStateChanged;

    /// Fired when clock tampering is detected
    event EventHandler<ClockTamperingDetectedEventArgs>? ClockTamperingDetected;

    /// Fired when system enters absolute lockdown
    event EventHandler<LockdownInitiatedEventArgs>? LockdownInitiated;
```

### Event Classes

```csharp
public class LicenseExpiryStateChangedEventArgs : EventArgs
{
    public LicenseExpiryState PreviousState { get; init; }
    public LicenseExpiryState CurrentState { get; init; }
    public DateTime Timestamp { get; init; }
    public string? Details { get; init; }
}

public class ClockTamperingDetectedEventArgs : EventArgs
{
    public DateTime ExpectedMinimumTime { get; init; }
    public DateTime ActualTime { get; init; }
    public TimeSpan Discrepancy { get; init; }
    public DateTime Timestamp { get; init; }
}

public class LockdownInitiatedEventArgs : EventArgs
{
    public string Reason { get; init; }
    public DateTime Timestamp { get; init; }
    public LicenseInfo? License { get; init; }
}
```

---

## 3️⃣ ITimeTamperingDetectionService Interface

**Ubicación:** `src/Core/Application/Interfaces/ITimeTamperingDetectionService.cs`

```csharp
public interface ITimeTamperingDetectionService
{
    /// Detect if system clock was set to earlier time
    /// Returns: true if tampering detected, false otherwise
    bool DetectTampering(LicenseInfo license);

    /// Update last trusted run in encrypted persistent storage
    Task UpdateLastTrustedRunAsync(LicenseInfo license);

    /// Get last trusted run time (or null if never recorded)
    DateTime? GetLastTrustedRun(LicenseInfo license);

    /// Grace minutes allowed for clock skew (NTP adjustments)
    /// Default: 10 minutes
    int ClockSkewGraceMinutes { get; }
}
```

---

## 4️⃣ SystemClockMonitor Implementation

**Ubicación:** `src/Infrastructure/Services/SystemClockMonitor.cs`

### Constructor

```csharp
public SystemClockMonitor(
    ILicenseService licenseService,
    ITimeTamperingDetectionService tamperingDetection,
    IReadOnlyModeService readOnlyMode)
```

### Key Methods

```csharp
/// Initialize and start continuous monitoring
public async Task InitializeAsync()

/// Stop monitoring (called on application shutdown)
public void Stop()

/// Internal: Continuous monitoring loop (runs every 60 seconds)
private async Task MonitoringLoopAsync(CancellationToken cancellationToken)

/// Internal: Evaluate current license state
private async Task EvaluateLicenseStateAsync(LicenseInfo license)

/// Internal: Enforce read-only mode
private async Task EnforceReadOnlyModeAsync(LicenseInfo license)

/// Internal: Enforce absolute lockdown
private async Task EnforceLockdownAsync(LicenseInfo license)

/// Internal: Handle clock tampering detection
private void HandleClockTampering(LicenseInfo license)

/// Internal: Update state and fire events
private void UpdateState(LicenseExpiryState newState, string reason)
```

---

## 5️⃣ TimeTamperingDetectionService Implementation

**Ubicación:** `src/Infrastructure/Services/TimeTamperingDetectionService.cs`

### Constructor

```csharp
public TimeTamperingDetectionService(string licenseDirectory)
```

### Key Methods

```csharp
/// Detect clock tampering
public bool DetectTampering(LicenseInfo license)

/// Update last trusted run in encrypted storage
public async Task UpdateLastTrustedRunAsync(LicenseInfo license)

/// Get last trusted run from encrypted storage
public DateTime? GetLastTrustedRun(LicenseInfo license)

/// Internal: Get file path for state storage
private string GetStateFilePath(string licenseId)
```

### Internal Structure

```csharp
private sealed class TrustedRunState
{
    public string LicenseId { get; set; }
    public DateTime LastTrustedRunUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
```

**Almacenamiento:** `{licenseDirectory}/{LicenseId}.trusted` (DPAPI encrypted)

---

## 6️⃣ Registro en DI (InfrastructureServiceExtensions.cs)

```csharp
// FASE 2 — Lifecycle Monitoring & Anti-Tampering
var licenseDir = Environment.GetEnvironmentVariable("CLINICOS_LICENSE_DIR");
if (string.IsNullOrWhiteSpace(licenseDir))
{
    licenseDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "SoftwareOS",
        "ClinicOS",
        "Licensing");
}

services.AddSingleton<ITimeTamperingDetectionService>(provider =>
    new TimeTamperingDetectionService(licenseDir));
services.AddSingleton<ISystemClockMonitor, SystemClockMonitor>();
```

---

## 7️⃣ Bootstrap Integration (App.xaml.cs)

### OnStartup Integration

```csharp
protected override void OnStartup(StartupEventArgs e)
{
    base.OnStartup(e);
    try
    {
        ConfigureServices();

        Task.Run(async () =>
        {
            await InitializeComplianceAndLicenseAsync();
            await InitializeDatabaseAsync();
            await InitializeSystemClockMonitorAsync();  // ← NEW
        }).GetAwaiter().GetResult();

        Dispatcher.Invoke(() => ShowSplashScreen());
    }
    catch (Exception ex) { /* ... */ }
}
```

### Event Subscription

```csharp
private async Task InitializeSystemClockMonitorAsync()
{
    var monitor = ServiceProvider.GetRequiredService<ISystemClockMonitor>();

    // State changes
    monitor.ExpiryStateChanged += (s, e) =>
    {
        Log.Warning("License: {Prev} → {Curr}. {Details}",
            e.PreviousState, e.CurrentState, e.Details);

        if (e.CurrentState == LicenseExpiryState.InGrace)
        {
            var notif = ServiceProvider.GetService<INotificationService>();
            notif?.ShowBanner(NotificationType.Warning,
                $"⚠ In grace period: {e.Details}", isDismissible: false);
        }
    };

    // Clock tampering
    monitor.ClockTamperingDetected += (s, e) =>
    {
        Log.Fatal("🚨 Clock tampering! Expected: {E}, Actual: {A}",
            e.ExpectedMinimumTime, e.ActualTime);
    };

    // Lockdown
    monitor.LockdownInitiated += (s, e) =>
    {
        Log.Error("Lockdown: {Reason}", e.Reason);
        var notif = ServiceProvider.GetService<INotificationService>();
        notif?.ShowBanner(NotificationType.Error,
            "❌ License expired. System locked.");
    };

    // Start monitoring
    await monitor.InitializeAsync();
}
```

---

## 🔄 Estado Flow Diagram

```
┌─────────────────────────────────────────────────────────────┐
│ ACTIVE                                                      │
│ DateTime.UtcNow <= ExpiresAtUtc                              │
│ ✅ Read + Write allowed                                     │
└────────────┬────────────────────────────────────────────────┘
             │ [Time passes, license expires]
             ↓ ExpiryStateChanged fired
┌─────────────────────────────────────────────────────────────┐
│ IN_GRACE (30 days)                                          │
│ ExpiresAtUtc < DateTime.UtcNow < GraceEndDate               │
│ ✅ Read-only mode enforced                                  │
│ ❌ Write operations blocked                                 │
│ ⚠️  Banner warning shown                                   │
└────────────┬────────────────────────────────────────────────┘
             │ [Grace period ends]
             ↓ LockdownInitiated fired
┌─────────────────────────────────────────────────────────────┐
│ EXPIRED (LOCKDOWN)                                          │
│ DateTime.UtcNow > GraceEndDate                              │
│ ❌ All access denied                                        │
│ ❌ Read + Write blocked                                     │
│ ❌ Red error banner shown                                   │
└─────────────────────────────────────────────────────────────┘
```

---

## 🕐 Monitoring Loop

```
App starts
    ↓
InitializeSystemClockMonitorAsync()
    ↓
monitor.InitializeAsync()
    ├─ [Sync] EvaluateLicenseStateAsync() [First evaluation]
    └─ [Async] MonitoringLoopAsync() starts background task
        ├─ Loop iteration 1 (immediate)
        ├─ Wait 60 seconds
        ├─ Loop iteration 2
        ├─ Wait 60 seconds
        └─ ... continues until app closes
```

---

## 📦 Files Summary

| File | Purpose | Status |
|------|---------|--------|
| `LicenseExpiryState.cs` | State enum | ✅ Created |
| `ISystemClockMonitor.cs` | Interface | ✅ Created |
| `ITimeTamperingDetectionService.cs` | Interface | ✅ Created |
| `SystemClockMonitor.cs` | Implementation | ✅ Created |
| `TimeTamperingDetectionService.cs` | Implementation | ✅ Created |
| `InfrastructureServiceExtensions.cs` | DI registration | ✅ Modified |
| `App.xaml.cs` | Bootstrap integration | ✅ Modified |

---

## 🚀 Usage Example

```csharp
// In any service or ViewModel:
public class MyService
{
    private readonly ISystemClockMonitor _monitor;

    public MyService(ISystemClockMonitor monitor)
    {
        _monitor = monitor;
    }

    public void CheckLicenseStatus()
    {
        if (_monitor.IsInLockdown)
        {
            // System is locked - deny all operations
            throw new InvalidOperationException("System locked due to license expiration");
        }

        if (_monitor.CurrentExpiryState == LicenseExpiryState.InGrace)
        {
            // Warn user but allow operations
            Console.WriteLine($"License expires soon: {_monitor.RemainingGraceTime}");
        }

        // Proceed with normal operations
    }
}
```

---

## ⚠️ Important Notes

1. **Singleton:** Both services are registered as singletons - shared across entire app
2. **Thread-Safe:** Uses `CancellationTokenSource` and `async/await` for safety
3. **Encrypted Storage:** Uses DPAPI - cannot be read on different machines
4. **Background Monitoring:** Continues every 60 seconds automatically
5. **Events:** Applications must subscribe to handle state changes appropriately
6. **PostgreSQL-Only:** No SQLite dependencies - all persistent storage via PostgreSQL or DPAPI

