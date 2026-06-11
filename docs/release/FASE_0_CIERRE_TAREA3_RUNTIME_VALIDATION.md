# FASE 0 - TAREA 3: Runtime Validation

## Objective

Validate:
- Arranque limpio
- Splash
- Login
- Apertura Shell principal

Sin errores fatales.

---

## Current Status

**BLOCKER:** PostgreSQL binaries missing from source tree.

**Root cause:** `src\Infrastructure\Database\pg_bin\` contains only `binaries.sha256` (64 bytes), no postgres.exe or other binaries.

**Impact:** Application cannot start. Runtime validation cannot proceed until binaries are populated.

---

## Validation Checklist

### 1. Arranque Limpio (Clean Startup)

**Expected behavior:**
- Application launches without crashes
- No unhandled exceptions
- Serilog initializes successfully
- Configuration loads from appsettings.json
- Service provider builds successfully
- All services registered without errors

**Validation points:**
- [ ] Application executable starts
- [ ] No crash on startup
- [ ] Log file created at `%LocalAppData%\SoftwareOS\logs\app.log`
- [ ] Log shows "=== Database Initialization - BEGIN ==="
- [ ] No critical errors in log before splash screen

**Known issues:**
- PostgreSQL binary validation will fail (FileNotFoundException)
- Application will crash at PostgresProcessManager constructor

---

### 2. Splash Screen

**Expected behavior:**
- SplashWindow displays
- Version text shows correct build variant
- Status text updates through initialization phases
- PostgreSQL health check runs
- License validation UI appears if needed
- Privacy notice appears after successful validation

**Validation points:**
- [ ] SplashWindow.Show() succeeds
- [ ] Version text displays correctly (ClinicOS-Demo, ClinicOS-Admin, etc.)
- [ ] Status text updates: "Inicializando sistema..." → "Cargando configuración regional..." → "Validando PostgreSQL embebido..."
- [ ] PostgresStartupHealthCheck.CheckAsync() executes
- [ ] If PostgreSQL healthy: continues to license validation
- [ ] If PostgreSQL unhealthy: shows error MessageBox and shuts down
- [ ] License validation UI appears if license missing/invalid
- [ ] PrivacyNoticeWindow appears after successful validation
- [ ] SplashWindow closes after PrivacyNoticeWindow opens

**Known issues:**
- PostgreSQL health check will fail (binaries missing)
- Error MessageBox will appear: "PostgreSQL portable no pudo iniciar"
- Application will shutdown

---

### 3. Login

**Expected behavior:**
- Login screen appears after privacy notice acceptance
- Username/password fields functional
- Login button validates credentials
- Successful login opens main shell
- Failed login shows error message
- Login attempts tracked

**Validation points:**
- [ ] LoginWindow displays
- [ ] Username field accepts input
- [ ] Password field accepts input
- [ ] Login button clickable
- [ ] AuthService validates credentials
- [ ] Successful login creates UserSession
- [ ] Failed login increments LoginAttempt counter
- [ ] Main shell opens after successful login
- [ ] Inactivity timer starts after login

**Known issues:**
- Cannot reach login screen due to PostgreSQL startup failure

---

### 4. Apertura Shell Principal (Main Shell)

**Expected behavior:**
- MainWindow opens
- Navigation service initializes
- Dashboard loads
- User permissions applied
- RBAC filters UI elements
- All modules accessible based on user role

**Validation points:**
- [ ] MainWindow.Show() succeeds
- [ ] NavigationService initialized
- [ ] DashboardViewModel loaded
- [ ] Main menu displays
- [ ] User role determines visible modules
- [ ] RBAC navigation middleware active
- [ ] No UI rendering errors
- [ ] All data bindings resolve

**Known issues:**
- Cannot reach main shell due to PostgreSQL startup failure

---

## Validation Procedure

### Prerequisite: Populate PostgreSQL Binaries

**Before runtime validation can proceed, complete one of:**

**Option A:** Extract PostgreSQL portable to `tools\pgsql-portable\`
```bash
# Download PostgreSQL 16.x for Windows (x64)
# Extract to tools\pgsql-portable\
```

**Option B:** Place binaries in `src\Infrastructure\Database\pg_bin\`
```
Required files:
- postgres.exe
- pg_isready.exe
- pg_ctl.exe
- initdb.exe
- All required DLLs
- lib/ and share/ directories
```

**Option C:** Git LFS pull (if binaries were tracked)
```bash
git lfs pull
```

### Validation Steps

1. **Build the application**
   ```bash
   dotnet build src/Presentation/OS.Presentation.csproj
   ```

2. **Verify binaries in output**
   ```bash
   dir src\Presentation\bin\Debug\net8.0-windows\Database\bin\postgres.exe
   ```

3. **Run the application**
   ```bash
   src\Presentation\bin\Debug\net8.0-windows\ClinicOS_Demo_ES.exe
   ```

4. **Monitor log file**
   ```bash
   # Open in real-time
   type %LocalAppData%\SoftwareOS\logs\app.log
   ```

5. **Validate each checkpoint**
   - Check for clean startup
   - Verify splash screen appears
   - Confirm PostgreSQL health check passes
   - Validate license flow
   - Confirm login screen appears
   - Verify main shell opens

---

## Expected Log Sequence

```
[INFO] === Database Initialization - BEGIN ===
[INFO] AppContext.BaseDirectory: {path}
[INFO] Initializing protected data directory: {path}
[INFO] Starting PostgreSQL process manager...
[INFO] === PostgreSQL Bootstrap - Path Validation ===
[INFO] AppContext.BaseDirectory: {path}
[INFO] Expected bin directory: {path}
[INFO] postgres.exe exists: True
[INFO] pg_isready.exe exists: True
[INFO] === PostgreSQL Bootstrap - Path Validation SUCCESS ===
[INFO] PostgreSQL process started successfully
[INFO] Starting database migrations...
✓ ClinicDb migrations applied successfully
✓ LicenseDb migrations applied successfully
✓ AuditDb migrations applied successfully
[INFO] === Database Initialization - COMPLETE ===
[INFO] === PostgreSQL Startup Health Check - BEGIN ===
[INFO] postgres.exe exists: True
[INFO] Starting PostgreSQL process manager...
[INFO] PostgreSQL process started successfully
[INFO] PostgreSQL process started, waiting for readiness...
[INFO] === PostgreSQL Startup Health Check - SUCCESS ===
```

---

## Failure Modes

### Failure Mode 1: PostgreSQL Binaries Missing
**Symptom:** FileNotFoundException at PostgresProcessManager constructor
**Log:** "postgres.exe NOT FOUND at {path}"
**Resolution:** Populate PostgreSQL binaries (see Prerequisite above)

### Failure Mode 2: PostgreSQL Startup Failure
**Symptom:** InvalidOperationException during StartAsync
**Log:** "PostgreSQL portable no inició durante la inicialización de base de datos"
**Resolution:** Check postgres.log for PostgreSQL errors, verify certificates

### Failure Mode 3: SSL/TLS Mismatch
**Symptom:** Npgsql connection rejected
**Log:** "SSL connection requested. No SSL enabled connection from this host is configured."
**Resolution:** See TAREA 1 TLS Diagnosis document

### Failure Mode 4: License Validation Failure
**Symptom:** Application shuts down after splash
**UI:** "Licencia no activa" MessageBox
**Resolution:** Import valid license file with correct PIN

### Failure Mode 5: Migration Failure
**Symptom:** Exception during MigrateAllDatabasesAsync
**Log:** "✗ Error applying ClinicDb migrations: {error}"
**Resolution:** Check database permissions, PostgreSQL version compatibility

---

## Status

**TAREA 3 - Runtime Validation:** BLOCKED
- ❌ Cannot validate clean startup (PostgreSQL binaries missing)
- ❌ Cannot validate splash screen (application doesn't start)
- ❌ Cannot validate login (application doesn't start)
- ❌ Cannot validate main shell (application doesn't start)

**Prerequisite:** Complete PostgreSQL binary population (see RUNTIME_BOOTSTRAP_FIX.md)

**Next steps:**
1. Populate PostgreSQL binaries
2. Rebuild application
3. Execute validation procedure
4. Document results
