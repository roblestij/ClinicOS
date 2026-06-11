# FASE 0 - TAREA 4: Licenses

## Objective

Validar:
- Licencia válida
- PIN obligatorio
- Importación
- Revalidación
- Expiración

Entregable: Matriz de pruebas.

---

## License Validation Flow

### Startup Validation (App.xaml.cs)

```csharp
private async Task InitializeComplianceAndLicenseAsync()
{
    var complianceManager = ServiceProvider.GetRequiredService<IComplianceManager>();
    complianceManager.InitializeForRegion(...);
    
    var licenseService = ServiceProvider.GetRequiredService<ILicenseService>();
    await licenseService.ValidateCurrentMachineAsync().ConfigureAwait(false);
    await licenseService.CheckAndActivatePendingLicenseAsync(string.Empty).ConfigureAwait(false);
    ServiceProvider.GetRequiredService<IReadOnlyModeService>().Refresh();
}
```

**Sequence:**
1. Compliance manager initialization
2. License validation against current machine
3. Pending license activation check
4. Read-only mode refresh

### Splash Screen Validation (SplashWindow.xaml.cs)

```csharp
private async Task<bool> EnsureLicenseActivatedAsync(ILicenseService licenseService)
{
    if (licenseService.Current.CanWrite)
        return true;
    
    if (RequiresActivation(licenseService.Current.Status))
    {
        // Prompt to import license file
        return await ImportLicenseAsync();
    }
    
    if (licenseService.Current.Status == LicenseStatus.InvalidPin)
    {
        // Prompt for PIN
        var pin = PromptForLicensePin();
        await licenseService.ValidateCurrentMachineAsync(pin);
        return licenseService.Current.CanWrite;
    }
    
    // Show status reason and shutdown
    return false;
}
```

**Sequence:**
1. Check if CanWrite (already valid)
2. If missing/invalid signature: prompt import
3. If invalid PIN: prompt PIN
4. Otherwise: show error and shutdown

---

## License Status States

| Status | Description | CanWrite | AccessLevel | Recovery Action |
|--------|-------------|----------|-------------|----------------|
| **Active** | Valid license, HWID matches, not expired | ✅ Yes | ReadWrite | None |
| **Missing** | No license file found | ❌ No | ReadOnly | Import license file |
| **InvalidSignature** | License signature doesn't match V2 certificate | ❌ No | ReadOnly | Import valid license |
| **InvalidPin** | PIN required but not provided/invalid | ❌ No | ReadOnly | Provide correct PIN |
| **Expired** | License expiration date passed | ❌ No | ReadOnly | Renew license |
| **HardwareMismatch** | HWID doesn't match licensed machine | ❌ No | ReadOnly | Import license for this machine |
| **DeviceLimitExceeded** | Too many devices activated | ❌ No | ReadOnly | Deactivate other device |
| **Revoked** | License revoked by issuer | ❌ No | ReadOnly | Contact issuer |

---

## Validation Matrix

### Test Case 1: Valid License - Active

**Preconditions:**
- Valid license file exists in license directory
- HWID matches licensed machine
- License not expired
- PIN not required or already provided

**Steps:**
1. Start application
2. Observe splash screen
3. Check license status

**Expected Results:**
- [ ] LicenseService.Current.Status == LicenseStatus.Active
- [ ] LicenseService.Current.CanWrite == true
- [ ] LicenseService.Current.AccessLevel == DataAccessLevel.ReadWrite
- [ ] No license import prompt
- [ ] No PIN prompt
- [ ] Application proceeds to login screen
- [ ] ReadOnlyModeService.IsReadOnlyMode == false

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 2: Missing License

**Preconditions:**
- No license file in license directory

**Steps:**
1. Delete license file (if exists)
2. Start application
3. Observe splash screen behavior

**Expected Results:**
- [ ] LicenseService.Current.Status == LicenseStatus.Missing
- [ ] LicenseService.Current.CanWrite == false
- [ ] MessageBox appears: "No se encontró una licencia válida. ¿Desea importar un archivo .key?"
- [ ] User can select "Yes" to import
- [ ] User can select "No" to shutdown
- [ ] If "Yes": OpenFileDialog appears for .key file selection
- [ ] PIN dialog appears after file selection
- [ ] After successful import: license becomes Active

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 3: Invalid Signature (V1 Certificate)

**Preconditions:**
- License file signed with old V1 certificate (revoked thumbprint)

**Steps:**
1. Place V1-signed license file in license directory
2. Start application
3. Observe splash screen behavior

**Expected Results:**
- [ ] LicenseService.Current.Status == LicenseStatus.InvalidSignature
- [ ] LicenseService.Current.CanWrite == false
- [ ] MessageBox appears: "No se encontró una licencia válida. ¿Desea importar un archivo .key?"
- [ ] StatusReason indicates signature validation failure
- [ ] User must import V2-signed license

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 4: PIN Required - Valid PIN

**Preconditions:**
- License requires PIN (PIN mandatory in license)
- PIN not yet provided for this session

**Steps:**
1. Start application with PIN-required license
2. Observe splash screen behavior
3. Enter correct PIN in PIN dialog
4. Submit

**Expected Results:**
- [ ] LicenseService.Current.Status == LicenseStatus.InvalidPin (initially)
- [ ] PIN dialog appears
- [ ] After entering correct PIN: status becomes Active
- [ ] LicenseService.Current.CanWrite == true
- [ ] Application proceeds to login screen

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 5: PIN Required - Invalid PIN

**Preconditions:**
- License requires PIN
- PIN not yet provided

**Steps:**
1. Start application with PIN-required license
2. Enter incorrect PIN in PIN dialog
3. Submit

**Expected Results:**
- [ ] PIN dialog shows error
- [ ] Status remains InvalidPin
- [ ] CanWrite remains false
- [ ] User can retry PIN
- [ ] After multiple failures: may lockout (verify lockout behavior)

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 6: Expired License

**Preconditions:**
- License file with expiration date in the past

**Steps:**
1. Place expired license file in license directory
2. Start application
3. Observe splash screen behavior

**Expected Results:**
- [ ] LicenseService.Current.Status == LicenseStatus.Expired
- [ ] LicenseService.Current.CanWrite == false
- [ ] LicenseService.Current.AccessLevel == DataAccessLevel.ReadOnly
- [ ] MessageBox shows: "Licencia no activa" with expiration reason
- [ ] Application may enter read-only mode (verify behavior)
- [ ] User must import renewed license

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 7: Hardware Mismatch

**Preconditions:**
- License file with HWID for different machine

**Steps:**
1. Place license with mismatched HWID in license directory
2. Start application
3. Observe splash screen behavior

**Expected Results:**
- [ ] LicenseService.Current.Status == LicenseStatus.HardwareMismatch
- [ ] LicenseService.Current.CanWrite == false
- [ ] MessageBox appears: "No se encontró una licencia válida. ¿Desea importar un archivo .key?"
- [ ] StatusReason indicates HWID mismatch
- [ ] User must import license for this machine

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 8: Device Limit Exceeded

**Preconditions:**
- License with device limit (e.g., 2 devices)
- Already activated on 2 other machines

**Steps:**
1. Attempt to activate on third machine
2. Observe behavior

**Expected Results:**
- [ ] LicenseService.Current.Status == LicenseStatus.DeviceLimitExceeded
- [ ] LicenseService.Current.CanWrite == false
- [ ] StatusReason indicates device limit
- [ ] User must deactivate another device first

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 9: License Import - Valid File

**Preconditions:**
- No valid license currently
- Valid V2-signed .key file available

**Steps:**
1. Start application
2. Click "Yes" to import license when prompted
3. Select valid .key file
4. Enter correct PIN if required
5. Submit

**Expected Results:**
- [ ] OpenFileDialog opens
- [ ] File selection succeeds
- [ ] PIN dialog appears if PIN required
- [ ] LicenseService.ImportLicenseKeyAsync() succeeds
- [ ] License copied to license directory
- [ ] License validated against current machine
- [ ] Status becomes Active
- [ ] CanWrite becomes true
- [ ] Application proceeds to login screen

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 10: License Import - Invalid File

**Preconditions:**
- No valid license currently
- Invalid/corrupted .key file available

**Steps:**
1. Start application
2. Click "Yes" to import license
3. Select invalid .key file
4. Submit

**Expected Results:**
- [ ] OpenFileDialog opens
- [ ] File selection succeeds
- [ ] ImportLicenseKeyAsync() throws exception
- [ ] MessageBox shows error: "Error al importar licencia: {error}"
- [ ] License not activated
- [ ] User can retry import

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 11: License Revalidation

**Preconditions:**
- Valid active license
- Application running for extended period

**Steps:**
1. Start application with valid license
2. Let application run
3. Trigger revalidation (via LicenseValidationService or timer)

**Expected Results:**
- [ ] LicenseValidationService.ValidateWithServerAsync() called
- [ ] If server reachable: validates against server
- [ ] If server unreachable: uses cached validation
- [ ] LastValidServerCheck timestamp updated
- [ ] License status remains Active if still valid
- [ ] No disruption to user session

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 12: License Expiration During Runtime

**Preconditions:**
- License near expiration
- Application running

**Steps:**
1. Start application with license expiring soon
2. Let application run past expiration time
3. Attempt write operation

**Expected Results:**
- [ ] LicenseService.Current.Status becomes Expired
- [ ] CanWrite becomes false
- [ ] Write operations blocked
- [ ] User notified of expiration
- [ ] Application may enter read-only mode

**Actual Results:** _BLOCKED - Runtime not functional_

---

## PIN Validation Matrix

| Scenario | PIN Required | PIN Provided | PIN Valid | Expected Status | Expected CanWrite |
|----------|--------------|--------------|-----------|-----------------|-------------------|
| No PIN required | No | N/A | N/A | Active | true |
| PIN required, valid PIN | Yes | Yes | Yes | Active | true |
| PIN required, invalid PIN | Yes | Yes | No | InvalidPin | false |
| PIN required, no PIN | Yes | No | N/A | InvalidPin | false |
| PIN optional, no PIN | Optional | No | N/A | Active | true |

---

## Certificate Thumbprint Validation

**Current V2 Certificate Thumbprint:** `F26606BF05680D0C3E63BAE3305D283B24DBC76C`

**Validation:**
- [ ] License signature validated against V2 certificate thumbprint
- [ ] V1 thumbprints (revoked) rejected
- [ ] Invalid thumbprints rejected
- [ ] Certificate chain validation performed

**Revoked Thumbprints (from FASE 0 requirements):**
- [ ] All V1 thumbprints in revocation list
- [ ] Revocation list checked during validation
- [ ] Revoked licenses rejected

---

## License File Storage

**Location:** `{ProgramData}\SoftwareOS\ClinicOS\Licensing\ClinicOS.key`

**Validation:**
- [ ] License file exists in correct location
- [ ] License file readable by application
- [ ] License file protected (permissions)
- [ ] License state file exists: `license.state`
- [ ] State file tracks last validation

---

## Hardware Binding Validation

**HWID Components:**
- CPU ID
- Motherboard ID

**Validation:**
- [ ] HWID computed correctly on current machine
- [ ] License HWID matches current machine
- [ ] HWID comparison case-insensitive
- [ ] HWID hash consistent across runs

---

## Clock Skew Validation

**Configuration:** `ClockSkewGraceMinutes: 10`

**Validation:**
- [ ] License expiration allows 10-minute grace period
- [ ] System clock slightly ahead doesn't cause immediate expiration
- [ ] System clock slightly behind doesn't allow indefinite extension
- [ ] Grace period applied correctly

---

## Anti-Tampering Validation

**Configuration:** `EnableAntiTampering: true`

**Validation:**
- [ ] License file integrity checked
- [ ] License file modification detected
- [ ] Tampered license rejected
- [ ] Tampering attempt logged

---

## Debugger Detection Validation

**Configuration:** `EnableDebuggerDetection: true`

**Validation:**
- [ ] Debugger presence detected
- [ ] License validation affected by debugger (verify behavior)
- [ ] Debugger attempt logged

---

## Virtual Machine Detection Validation

**Configuration:** `EnableVirtualMachineDetection: true`

**Validation:**
- [ ] Virtual machine environment detected
- [ ] License validation affected by VM (verify behavior)
- [ ] VM detection logged

---

## Status

**TAREA 4 - Licenses:** DOCUMENTED
- ✅ License validation flow documented
- ✅ License status states documented
- ✅ 12 test cases defined
- ✅ PIN validation matrix created
- ✅ Certificate thumbprint validation documented
- ✅ Hardware binding validation documented
- ✅ Clock skew validation documented
- ✅ Anti-tampering validation documented
- ❌ **BLOCKED:** Cannot execute tests (runtime not functional)

**Prerequisite:** Complete PostgreSQL binary population (see RUNTIME_BOOTSTRAP_FIX.md)

**Next steps:**
1. Populate PostgreSQL binaries
2. Execute test cases 1-12
3. Document actual results
4. Verify all validations pass
