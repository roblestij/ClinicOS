# Demo Mode Architecture

## Overview

Demo Mode is a deployment configuration that allows ClinicOS to run without requiring a license, HWID validation, or activation. This mode is designed for demonstration, evaluation, and testing purposes, providing a fully functional read-only experience with pre-populated fictitious data.

## Architecture

### Core Components

#### 1. DeploymentMode Infrastructure

**Location:** `src/Presentation/Configuration/`

- **DeploymentMode.cs**: Enum defining deployment modes (Unknown, SoftDev, Demo, Standalone, Lan)
- **DeploymentCapabilities.cs**: Class defining capabilities for each mode (RequiresLicense, RequiresHWID, AllowsWriteOperations, etc.)
- **IDeploymentModeService.cs**: Interface for deployment mode service
- **DeploymentModeService.cs**: Implementation that determines current mode from:
  1. Environment Variable: `CLINICOS_DEPLOYMENT_MODE`
  2. AppSettings: `DeploymentMode`
  3. Build Symbol: `BuildInfo.DeploymentMode` (compile-time fallback)

#### 2. License/HWID Bypass

**Location:** `src/Presentation/App.xaml.cs`

The `InitializeComplianceAndLicenseAsync()` method checks if the deployment mode is Demo before performing license validation:

```csharp
if (deploymentModeService.IsDemo)
{
    var auditService = ServiceProvider.GetRequiredService<IAuditService>();
    await auditService.LogInfoAsync("DEMO_MODE", "DEMO_MODE_STARTED", 
        "Demo mode initialized - license validation bypassed");
    return;
}
```

This ensures that in Demo mode:
- No license file is required
- No HWID validation occurs
- No PIN is required
- No expiration checks occur
- No activation is needed

#### 3. Read-Only Restrictions

**Location:** `src/Infrastructure/Security/ReadOnlyModeService.cs`

The `ReadOnlyModeService` is enhanced to check `DeploymentCapabilities.AllowsWriteOperations`:

```csharp
public bool IsReadOnlyMode => _runtimeAccessPolicy.IsReadOnly || 
    !_deploymentModeService.Capabilities.AllowsWriteOperations;
```

In Demo mode, `AllowsWriteOperations` is `false`, which means:
- Create operations are blocked
- Edit operations are blocked
- Delete operations are blocked
- Import operations are blocked
- Export of sensitive data is blocked
- Critical configuration changes are blocked

Allowed operations in Demo mode:
- Login
- Navigation
- Dashboard viewing
- Patient viewing
- Medical record viewing
- Report viewing
- Audit log viewing
- Search operations
- Query operations

#### 4. Demo Data Seeder

**Location:** `src/Infrastructure/Data/DemoDataSeeder.cs`

The `DemoDataSeeder` populates the database with fictitious data when in Demo mode and the database is empty. It seeds:

- **Specialties**: Cardiology, Neurology, Pediatrics, Orthopedics, Dermatology
- **Doctor Titles**: Titles associated with each specialty
- **Users**: 4 demo users (Admin, 2 Doctors, 1 Staff) with password "Demo123!"
- **Patients**: 5 fictitious patients with DEMO-prefixed identification numbers
- **Medical Records**: Sample medical records for each patient
- **Appointments**: Sample appointments with various statuses
- **Medications**: 5 sample medications with inventory data

All data is completely fictional and clearly marked as demo data (e.g., CEDULA = "DEMO-001").

#### 5. Visual Indicators

**Locations:** 
- `src/Presentation/UI/Views/LoginWindow.xaml` and `.xaml.cs`
- `src/Presentation/UI/Views/MainWindow.xaml` and `.xaml.cs`

Both login and main windows display a prominent orange banner:

```
⚠ MODO DEMOSTRACIÓN - Solo lectura
```

This banner is only visible when `DeploymentMode == Demo` and provides clear visual indication to users that they are in demonstration mode.

#### 6. Audit Logging

**Location:** `src/Infrastructure/Security/ReadOnlyModeService.cs`

Demo mode logs two specific audit events:

1. **DEMO_MODE_STARTED**: Logged when the application starts in Demo mode
2. **DEMO_WRITE_BLOCKED**: Logged when a write operation is attempted in Demo mode

The `LogDemoWriteBlockedAsync()` method logs to both Serilog and the audit service:

```csharp
public async Task LogDemoWriteBlockedAsync(string operationType, string? details = null)
{
    if (_deploymentModeService.IsDemo)
    {
        Log.Warning("Demo write blocked: {OperationType} - {Details}", 
            operationType, details ?? "No details");

        if (_auditService != null)
        {
            await _auditService.LogInfoAsync(
                "DEMO_MODE",
                "DEMO_WRITE_BLOCKED",
                $"Operation: {operationType}. Details: {details ?? "No details"}");
        }
    }
}
```

## Deployment Configuration

### Setting Demo Mode

Demo mode can be activated in three ways (in priority order):

1. **Environment Variable** (Highest Priority):
   ```bash
   set CLINICOS_DEPLOYMENT_MODE=Demo
   ```

2. **AppSettings**:
   ```json
   {
     "DeploymentMode": "Demo"
   }
   ```

3. **Build Symbol** (Lowest Priority):
   ```bash
   dotnet build -p:CLINICOS_BUILD_DEMO=true
   ```

### DeploymentCapabilities by Mode

| Mode | RequiresLicense | RequiresHWID | AllowsWriteOperations | SupportsLan | SupportsUserProvisioning | SupportsCentralServer |
|------|----------------|--------------|----------------------|------------|-------------------------|----------------------|
| SoftDev | false | false | true | true | true | true |
| Demo | false | false | false | false | false | false |
| Standalone | true | true | true | false | true | false |
| Lan | true | true | true | true | true | true |

## Security Considerations

### Data Isolation

- Demo data is completely fictional and marked with "DEMO" prefixes
- Demo mode uses a separate database instance (no risk to production data)
- No real patient data is ever used in demo mode

### Audit Trail

- All demo mode starts are logged
- All blocked write operations are logged
- Audit logs clearly indicate demo mode operations

### No License Bypass in Production

- Demo mode is explicitly designed for demonstration only
- The visual banner prevents confusion with production installations
- Read-only restrictions prevent data modification
- No sensitive operations are permitted in demo mode

## Testing

Comprehensive automated tests are provided in `src/Core/OS.Tests/DemoModeTests.cs`:

1. **DeploymentModeService Tests**: Verify mode detection from various sources
2. **ReadOnlyModeService Tests**: Verify read-only restrictions in Demo mode
3. **DemoDataSeeder Tests**: Verify data seeding behavior
4. **Integration Tests**: Verify end-to-end Demo mode behavior

All tests validate that:
- Demo mode does not require license
- Demo mode does not require HWID
- Write operations are blocked in Demo mode
- Demo data is seeded correctly
- Audit logging works as expected

## Migration Path

To migrate from Demo mode to a licensed deployment:

1. Set the deployment mode to Standalone or Lan
2. Install a valid license file
3. The application will require license validation on next start
4. Demo data can be cleared or migrated as needed

## Compliance Notes

Demo mode is designed to comply with:
- HIPAA requirements for demonstration systems (no real PHI)
- Software licensing best practices (clear separation of demo and production)
- Audit trail requirements (all demo operations logged)

## Future Enhancements

Potential future enhancements for Demo mode:
- Time-limited demo mode (e.g., 30-day trial)
- Demo mode with limited feature set
- Demo mode with sample data export/import
- Demo mode analytics (track demo usage patterns)
