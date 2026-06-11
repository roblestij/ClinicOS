# FASE 0 - TAREA 2: Startup Ordering

## Objective

Validate exact startup sequence and determine:
- What occurs first
- What exceptions are silenced
- What dependencies are mandatory

---

## Startup Sequence Diagram

```
┌─────────────────────────────────────────────────────────────────┐
│ App.OnStartup (App.xaml.cs)                                     │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│ 1. ConfigureServices()                                         │
│    - Initialize Serilog                                          │
│    - Build Configuration (appsettings.json)                     │
│    - Initialize SecureCredentialService                          │
│    - Build Secure Configuration                                 │
│    - services.AddInfrastructureServices(secureConfiguration)     │
│      ├─ Register PostgresProcessManager (Singleton)             │
│      ├─ Register PostgresStartupHealthCheck (Singleton)         │
│      ├─ Register DataProtectionService (Singleton)              │
│      ├─ Register LicenseService (Singleton)                     │
│      ├─ Register ReadOnlyModeService (Singleton)               │
│      ├─ Register ComplianceManager (Singleton)                  │
│      ├─ AddMultiDbContexts()                                    │
│      │  ├─ Register ClinicDbContext (Scoped)                   │
│      │  ├─ Register LicenseDbContext (Scoped)                  │
│      │  ├─ Register AuditDbContext (Scoped)                    │
│      │  └─ Register LicenseValidationInterceptor (Scoped)       │
│      └─ Register all other services                             │
│    - Build ServiceProvider                                      │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│ 2. Task.Run(async () => {                                       │
│      await InitializeComplianceAndLicenseAsync();               │
│      await InitializeDatabaseAsync();                           │
│    }).GetAwaiter().GetResult();                                 │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│ 2a. InitializeComplianceAndLicenseAsync()                      │
│    - complianceManager.InitializeForRegion()                   │
│    - licenseService.ValidateCurrentMachineAsync()             │
│    - licenseService.CheckAndActivatePendingLicenseAsync()     │
│    - readOnlyModeService.Refresh()                             │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│ 2b. InitializeDatabaseAsync() (InfrastructureServiceExtensions)│
│    - Log "=== Database Initialization - BEGIN ==="             │
│    - Log AppContext.BaseDirectory                               │
│    ├─ TRY: Data directory protection                           │
│    │  - dataProtectionService.InitializeProtectedDataDirectoryAsync()│
│    │  - CATCH: Log Warning (SILENCED)                           │
│    │                                                             │
│    ├─ TRY: PostgreSQL startup                                   │
│    │  - PostgresProcessManager.StartAsync()                    │
│    │    ├─ ValidatePaths() - THROWS if invalid                  │
│    │    ├─ EnsureDirectories()                                  │
│    │    ├─ ValidateBinaryIntegrity()                           │
│    │    ├─ EnsureDataDirectory()                               │
│    │    ├─ WritePgHba()                                        │
│    │    ├─ StartPostgresProcessAsync()                         │
│    │    └─ WaitForServerReadyAsync()                            │
│    │  - CATCH: Log Error + THROW (NOT SILENCED)                 │
│    │                                                             │
│    └─ Log "Starting database migrations..."                     │
│       - MultiDbContextConfiguration.MigrateAllDatabasesAsync() │
│         ├─ Create Scope                                         │
│         ├─ ClinicDbContext.Database.MigrateAsync()              │
│         │  ├─ DbContext CREATED (first use)                     │
│         │  ├─ LicenseValidationInterceptor APPLIED              │
│         │  ├─ SSL Connection Attempted                          │
│         │  └─ THROWS if migration fails                        │
│         ├─ LicenseDbContext.Database.MigrateAsync()             │
│         │  ├─ DbContext CREATED (first use)                     │
│         │  ├─ LicenseValidationInterceptor APPLIED              │
│         │  ├─ SSL Connection Attempted                          │
│         │  └─ THROWS if migration fails                        │
│         └─ AuditDbContext.Database.MigrateAsync()              │
│            ├─ DbContext CREATED (first use)                     │
│            ├─ LicenseValidationInterceptor APPLIED              │
│            ├─ SSL Connection Attempted                          │
│            └─ THROWS if migration fails                        │
│    - Log "=== Database Initialization - COMPLETE ==="          │
└─────────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────────┐
│ 3. Dispatcher.Invoke(() => ShowSplashScreen())                 │
│    - SplashWindow.Show()                                        │
│    - SplashWindow.OnLoaded()                                    │
│      ├─ PostgresStartupHealthCheck.CheckAsync()                │
│      │  ├─ Validate postgres.exe exists                         │
│      │  ├─ Validate pg_isready.exe exists                       │
│      │  ├─ _processManager.StartAsync()                        │
│      │  │  └─ NOTE: PostgresProcessManager is Singleton       │
│      │  │    If already started, returns Task.CompletedTask     │
│      │  └─ WaitForReadinessAsync()                              │
│      ├─ License validation UI                                   │
│      ├─ Login screen                                            │
│      └─ Main shell                                             │
└─────────────────────────────────────────────────────────────────┘
```

---

## Exception Handling Analysis

### Exceptions That Are SILENCED (Logged but don't crash)

1. **Data directory protection failure**
   - Location: `InitializeDatabaseAsync()` (line 143-147)
   - Behavior: `Log.Warning(ex, "...")` - continues execution
   - Impact: Non-critical, PostgreSQL can still start

2. **Database initialization failure in DEMO_VERSION**
   - Location: `App.xaml.cs` (line 194-200)
   - Behavior: Empty catch block in DEMO_VERSION only
   - Impact: Demo mode can run without database

### Exceptions That Are NOT SILENCED (Throw and crash)

1. **PostgreSQL startup failure**
   - Location: `InitializeDatabaseAsync()` (line 163-167)
   - Behavior: `Log.Error(ex, "...")` + `throw`
   - Impact: Application crashes, cannot continue

2. **PostgresProcessManager path validation failure**
   - Location: `PostgresProcessManager.ValidatePaths()` (line 76-97)
   - Behavior: Throws `DirectoryNotFoundException` or `FileNotFoundException`
   - Impact: Application crashes at startup

3. **Database migration failure**
   - Location: `MultiDbContextConfiguration.MigrateAllDatabasesAsync()` (line 175-209)
   - Behavior: `Console.WriteLine("✗ Error...")` + `throw`
   - Impact: Application crashes

4. **License validation failure**
   - Location: `InitializeComplianceAndLicenseAsync()` (line 182-185)
   - Behavior: No try-catch, throws propagate up
   - Impact: Application crashes

5. **Service provider build failure**
   - Location: `ConfigureServices()` (line 168)
   - Behavior: No try-catch in OnStartup
   - Impact: Application crashes with MessageBox

---

## Dependency Analysis

### Mandatory Dependencies (Failure = Crash)

1. **PostgreSQL binaries**
   - Required by: PostgresProcessManager
   - Validation: Constructor validates paths immediately
   - Failure mode: FileNotFoundException at startup

2. **PostgreSQL data directory**
   - Required by: PostgresProcessManager
   - Validation: Constructor validates path
   - Failure mode: DirectoryNotFoundException at startup

3. **PostgreSQL certificates**
   - Required by: PostgresProcessManager
   - Validation: Constructor validates server.crt and server.key
   - Failure mode: FileNotFoundException at startup

4. **Connection strings**
   - Required by: MultiDbContextConfiguration
   - Validation: Throws if missing at service registration
   - Failure mode: InvalidOperationException at startup

5. **License service**
   - Required by: InitializeComplianceAndLicenseAsync
   - Validation: Registered as singleton
   - Failure mode: InvalidOperationException if not found

6. **SSL/TLS configuration**
   - Required by: Npgsql connection
   - Validation: Certificate thumbprint validation callback
   - Failure mode: Connection rejected if thumbprint mismatch

### Optional Dependencies (Failure = Warning, continues)

1. **Data directory protection**
   - Required by: InitializeDatabaseAsync
   - Validation: Try-catch with warning
   - Failure mode: Logged warning, continues

---

## Critical Observation: Double PostgreSQL Startup

**Issue Identified:** PostgreSQL is started TWICE during startup

1. **First startup:** `InitializeDatabaseAsync()` calls `PostgresProcessManager.StartAsync()`
2. **Second startup:** `SplashWindow.OnLoaded()` calls `PostgresStartupHealthCheck.CheckAsync()` which calls `_processManager.StartAsync()`

**PostgresProcessManager.StartAsync() implementation:**
```csharp
public async Task StartAsync(CancellationToken cancellationToken = default)
{
    if (_postgresProcess is not null)
        return Task.CompletedTask;  // ← Already started guard
    
    // ... startup logic
}
```

**Behavior:** The second call is a no-op due to the guard clause, but it's still unnecessary.

---

## DbContext Creation Timing

**DbContexts are NOT created during service registration.**

**Actual creation timing:**
- ClinicDbContext: Created when `scope.ServiceProvider.GetRequiredService<ClinicDbContext>()` is called in `MigrateAllDatabasesAsync()`
- LicenseDbContext: Created when `scope.ServiceProvider.GetRequiredService<LicenseDbContext>()` is called in `MigrateAllDatabasesAsync()`
- AuditDbContext: Created when `scope.ServiceProvider.GetRequiredService<AuditDbContext>()` is called in `MigrateAllDatabasesAsync()`

**Connection timing:**
- SSL connection is attempted when DbContext is first used (during migration)
- This happens AFTER PostgreSQL process is started
- This happens AFTER PostgreSQL readiness is confirmed

---

## Startup Ordering Summary

| Step | Component | Order | Exception Handling | Dependency |
|------|-----------|-------|-------------------|------------|
| 1 | ConfigureServices | 1st | Crashes on failure | None |
| 2 | Compliance & License | 2nd | Crashes on failure | ServiceProvider |
| 3 | Data Directory Protection | 3rd | Warning only | ServiceProvider |
| 4 | PostgreSQL Process Start | 4th | Crashes on failure | Binaries, Certs, Data |
| 5 | PostgreSQL Ready Wait | 5th | Timeout exception | PostgreSQL Process |
| 6 | ClinicDbContext Migration | 6th | Crashes on failure | PostgreSQL Ready, SSL |
| 7 | LicenseDbContext Migration | 7th | Crashes on failure | PostgreSQL Ready, SSL |
| 8 | AuditDbContext Migration | 8th | Crashes on failure | PostgreSQL Ready, SSL |
| 9 | Splash Screen Show | 9th | Crashes on failure | None |
| 10 | Health Check (no-op) | 10th | Logs error only | PostgreSQL Process |

---

## Issues Identified

### Issue #1: Double PostgreSQL Startup
- **Severity:** Low (guard clause prevents actual double-start)
- **Impact:** Unnecessary code execution
- **Recommendation:** Remove health check startup call or make it conditional

### Issue #2: Health Check After Migrations
- **Severity:** Medium
- **Impact:** Health check runs AFTER migrations already succeeded
- **Current behavior:** Health check is redundant
- **Recommendation:** Move health check BEFORE migrations or remove entirely

### Issue #3: No Health Check During Initial Startup
- **Severity:** High
- **Impact:** If PostgreSQL starts but becomes unhealthy before migrations, migrations fail
- **Current behavior:** No validation between PostgreSQL start and migrations
- **Recommendation:** Add health check after PostgreSQL start, before migrations

---

## Status

**TAREA 2 - Startup Ordering:** COMPLETED
- ✅ Exact startup sequence validated
- ✅ Exception handling documented
- ✅ Mandatory vs optional dependencies identified
- ✅ Startup diagram created
- ✅ Issues identified (double startup, health check timing)
