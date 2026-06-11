# FASE 0 - TAREA 5: Enforcement

## Objective

Validar:
- Escritura permitida con licencia válida
- Escritura bloqueada con licencia inválida
- Escritura bloqueada con licencia expirada

Entregable: Resultados verificables.

---

## Enforcement Architecture

### LicenseValidationInterceptor

**Location:** `src\Infrastructure\Data\LicenseValidationInterceptor.cs`

**Purpose:** EF Core interceptor that validates license before write operations (SaveChanges).

**Registration:** Added to all three DbContexts in `MultiDbContextConfiguration.cs`:
- ClinicDbContext
- LicenseDbContext
- AuditDbContext

**Validation Flow:**
```
DbContext.SaveChangesAsync()
    ↓
LicenseValidationInterceptor.SavingChangesAsync()
    ↓
CanPerformWriteOperation()
    ↓
LicenseService.Current.CanWrite check
    ↓
ILicenseValidationService.CanWrite() check
    ↓
If either fails: throw InvalidOperationException
If both pass: allow SaveChanges
```

---

## Write Blocking Logic

### CanPerformWriteOperation() Implementation

```csharp
private bool CanPerformWriteOperation()
{
    var licenseInfo = _licenseService.Current;
    
    // Check 1: License exists
    if (licenseInfo == null)
    {
        _logger.LogWarning("No hay licencia válida");
        return false;
    }

    // Check 2: License allows write
    if (!licenseInfo.CanWrite)
    {
        _logger.LogWarning("Licencia no permite escritura. Estado: {Status}", licenseInfo.Status);
        return false;
    }

    // Check 3: Server validation allows write
    if (!_licenseValidationService.CanWrite())
    {
        _logger.LogWarning("Validación de licencia no permite escritura. Estado: {Status}", 
            _licenseValidationService.GetCurrentStatus());
        return false;
    }

    return true;
}
```

**Three-tier validation:**
1. **LicenseService.Current.CanWrite** - Local license status
2. **ILicenseValidationService.CanWrite()** - Server validation status
3. **Both must return true** - AND logic

---

## LicenseInfo.CanWrite Logic

**From LicenseInfo.cs:**
```csharp
public bool CanWrite =>
    Status == LicenseStatus.Active &&
    AccessLevel == DataAccessLevel.ReadWrite &&
    !IsClockTampered;
```

**Three conditions must ALL be true:**
1. `Status == LicenseStatus.Active`
2. `AccessLevel == DataAccessLevel.ReadWrite`
3. `!IsClockTampered`

**Any failure = Write blocked**

---

## ILicenseValidationService.CanWrite() Logic

**From LicenseValidationService.cs:**
```csharp
public bool CanWrite()
{
    if (_isDegradedMode)
        return false;

    return _licenseService.Current.CanWrite;
}
```

**Additional check:**
- Degraded mode (server unreachable) = Write blocked
- Otherwise: delegates to LicenseService.Current.CanWrite

---

## Validation Test Cases

### Test Case 1: Valid License - Write Allowed

**Preconditions:**
- License status: Active
- Access level: ReadWrite
- Clock not tampered
- Server validation: CanWrite = true
- Degraded mode: false

**Steps:**
1. Start application with valid license
2. Login successfully
3. Attempt write operation (e.g., create patient)
4. Call DbContext.SaveChangesAsync()

**Expected Results:**
- [ ] LicenseService.Current.Status == LicenseStatus.Active
- [ ] LicenseService.Current.AccessLevel == DataAccessLevel.ReadWrite
- [ ] LicenseService.Current.IsClockTampered == false
- [ ] LicenseService.Current.CanWrite == true
- [ ] ILicenseValidationService.CanWrite() == true
- [ ] LicenseValidationInterceptor.CanPerformWriteOperation() == true
- [ ] DbContext.SaveChangesAsync() succeeds
- [ ] Data written to database
- [ ] No InvalidOperationException thrown
- [ ] No audit log entry for blocked write

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 2: Invalid License - Write Blocked

**Preconditions:**
- License status: InvalidSignature or HardwareMismatch
- Access level: ReadOnly
- Clock not tampered

**Steps:**
1. Start application with invalid license
2. Attempt write operation
3. Call DbContext.SaveChangesAsync()

**Expected Results:**
- [ ] LicenseService.Current.Status != LicenseStatus.Active
- [ ] LicenseService.Current.AccessLevel == DataAccessLevel.ReadOnly
- [ ] LicenseService.Current.CanWrite == false
- [ ] LicenseValidationInterceptor.CanPerformWriteOperation() == false
- [ ] DbContext.SaveChangesAsync() throws InvalidOperationException
- [ ] Exception message: "Operación de escritura bloqueada: La licencia no permite modificaciones"
- [ ] Exception includes current status
- [ ] Audit log entry created: "WRITE_OPERATION_BLOCKED"
- [ ] Data NOT written to database
- [ ] Log warning: "Intento de escritura bloqueado por validación de licencia"

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 3: Expired License - Write Blocked

**Preconditions:**
- License status: Expired or ReadOnly
- Access level: ReadOnly
- Clock not tampered

**Steps:**
1. Start application with expired license
2. Attempt write operation
3. Call DbContext.SaveChangesAsync()

**Expected Results:**
- [ ] LicenseService.Current.Status == LicenseStatus.Expired (or ReadOnly)
- [ ] LicenseService.Current.AccessLevel == DataAccessLevel.ReadOnly
- [ ] LicenseService.Current.CanWrite == false
- [ ] LicenseValidationInterceptor.CanPerformWriteOperation() == false
- [ ] DbContext.SaveChangesAsync() throws InvalidOperationException
- [ ] Exception message: "Operación de escritura bloqueada: La licencia no permite modificaciones"
- [ ] Audit log entry created: "WRITE_OPERATION_BLOCKED"
- [ ] Data NOT written to database
- [ ] Log warning: "Intento de escritura bloqueado por validación de licencia"

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 4: Clock Tampered - Write Blocked

**Preconditions:**
- License status: Active
- Access level: ReadWrite
- Clock tampered (system clock rolled back)

**Steps:**
1. Start application with valid license
2. Manipulate system clock (rollback)
3. Attempt write operation
4. Call DbContext.SaveChangesAsync()

**Expected Results:**
- [ ] LicenseService.Current.Status == LicenseStatus.ClockTampered
- [ ] LicenseService.Current.IsClockTampered == true
- [ ] LicenseService.Current.CanWrite == false
- [ ] LicenseValidationInterceptor.CanPerformWriteOperation() == false
- [ ] DbContext.SaveChangesAsync() throws InvalidOperationException
- [ ] Audit log entry created: "WRITE_OPERATION_BLOCKED"
- [ ] Data NOT written to database
- [ ] Log warning: "Intento de escritura bloqueado por validación de licencia"

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 5: Degraded Mode - Write Blocked

**Preconditions:**
- License status: Active
- Access level: ReadWrite
- Server unreachable (degraded mode)

**Steps:**
1. Start application with valid license
2. Block network access to license server
3. Trigger degraded mode
4. Attempt write operation
5. Call DbContext.SaveChangesAsync()

**Expected Results:**
- [ ] LicenseService.Current.Status == LicenseStatus.Active
- [ ] LicenseService.Current.CanWrite == true
- [ ] ILicenseValidationService.IsDegradedMode == true
- [ ] ILicenseValidationService.CanWrite() == false
- [ ] LicenseValidationInterceptor.CanPerformWriteOperation() == false
- [ ] DbContext.SaveChangesAsync() throws InvalidOperationException
- [ ] Audit log entry created: "WRITE_OPERATION_BLOCKED"
- [ ] Data NOT written to database
- [ ] Log warning: "Validación de licencia no permite escritura"

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 6: Missing License - Write Blocked

**Preconditions:**
- No license file

**Steps:**
1. Delete license file
2. Start application
3. Attempt write operation
4. Call DbContext.SaveChangesAsync()

**Expected Results:**
- [ ] LicenseService.Current.Status == LicenseStatus.Missing
- [ ] LicenseService.Current.CanWrite == false
- [ ] LicenseValidationInterceptor.CanPerformWriteOperation() == false
- [ ] DbContext.SaveChangesAsync() throws InvalidOperationException
- [ ] Audit log entry created: "WRITE_OPERATION_BLOCKED"
- [ ] Data NOT written to database
- [ ] Log warning: "No hay licencia válida"

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 7: PIN Required Not Provided - Write Blocked

**Preconditions:**
- License requires PIN
- PIN not provided

**Steps:**
1. Start application with PIN-required license
2. Do not provide PIN
3. Attempt write operation
4. Call DbContext.SaveChangesAsync()

**Expected Results:**
- [ ] LicenseService.Current.Status == LicenseStatus.InvalidPin
- [ ] LicenseService.Current.CanWrite == false
- [ ] LicenseValidationInterceptor.CanPerformWriteOperation() == false
- [ ] DbContext.SaveChangesAsync() throws InvalidOperationException
- [ ] Audit log entry created: "WRITE_OPERATION_BLOCKED"
- [ ] Data NOT written to database
- [ ] Log warning: "Licencia no permite escritura. Estado: InvalidPin"

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Test Case 8: Device Limit Exceeded - Write Blocked

**Preconditions:**
- License with device limit
- More devices activated than allowed

**Steps:**
1. Activate license on max allowed devices
2. Attempt to activate on additional device
3. Attempt write operation
4. Call DbContext.SaveChangesAsync()

**Expected Results:**
- [ ] LicenseService.Current.Status == LicenseStatus.ReadOnly (or DeviceLimitExceeded)
- [ ] LicenseService.Current.CanWrite == false
- [ ] LicenseValidationInterceptor.CanPerformWriteOperation() == false
- [ ] DbContext.SaveChangesAsync() throws InvalidOperationException
- [ ] Audit log entry created: "WRITE_OPERATION_BLOCKED"
- [ ] Data NOT written to database
- [ ] Log warning: "Licencia no permite escritura"

**Actual Results:** _BLOCKED - Runtime not functional_

---

## Enforcement Matrix

| License Status | Access Level | Clock Tampered | Degraded Mode | Expected CanWrite | Expected Behavior |
|----------------|--------------|----------------|--------------|-------------------|------------------|
| Active | ReadWrite | No | No | ✅ true | Write allowed |
| Active | ReadWrite | No | Yes | ❌ false | Write blocked |
| Active | ReadWrite | Yes | No | ❌ false | Write blocked |
| Active | ReadWrite | Yes | Yes | ❌ false | Write blocked |
| Active | ReadOnly | No | No | ❌ false | Write blocked |
| Missing | ReadOnly | No | No | ❌ false | Write blocked |
| InvalidSignature | ReadOnly | No | No | ❌ false | Write blocked |
| InvalidPin | ReadOnly | No | No | ❌ false | Write blocked |
| Expired | ReadOnly | No | No | ❌ false | Write blocked |
| HardwareMismatch | ReadOnly | No | No | ❌ false | Write blocked |
| Revoked | ReadOnly | No | No | ❌ false | Write blocked |
| ClockTampered | ReadOnly | No | No | ❌ false | Write blocked |
| DeviceLimitExceeded | ReadOnly | No | No | ❌ false | Write blocked |

---

## Audit Logging

**When write is blocked:**
- Audit log entry created with:
  - Category: "SECURITY"
  - Action: "WRITE_OPERATION_BLOCKED"
  - Details: Current license status
  - User: Current user context

**Audit service call:**
```csharp
await _auditService.LogCriticalAsync(
    "SECURITY",
    "WRITE_OPERATION_BLOCKED",
    $"Intento de escritura bloqueado. Estado: {_licenseValidationService.GetCurrentStatus()}",
    null);
```

**Validation:**
- [ ] Audit log entry created for each blocked write
- [ ] Audit log includes license status
- [ ] Audit log includes timestamp
- [ ] Audit log includes user context
- [ ] Audit log persists to AuditDbContext

---

## Error Messages

**InvalidOperationException message:**
```
"Operación de escritura bloqueada: La licencia no permite modificaciones. 
Estado actual: {CurrentStatus}"
```

**Validation:**
- [ ] Error message is clear and user-friendly
- [ ] Error message includes current status
- [ ] Error message is in Spanish (as configured)
- [ ] Error message is logged with warning level
- [ ] Error propagates to UI layer

---

## Coverage by DbContext

**All three DbContexts have the interceptor:**
- [ ] ClinicDbContext - has LicenseValidationInterceptor
- [ ] LicenseDbContext - has LicenseValidationInterceptor
- [ ] AuditDbContext - has LicenseValidationInterceptor

**Validation:**
- [ ] Write operations to ClinicDb are blocked when license invalid
- [ ] Write operations to LicenseDb are blocked when license invalid
- [ ] Write operations to AuditDb are blocked when license invalid
- [ ] Read operations are NOT blocked (interceptor only on SaveChanges)

---

## Status

**TAREA 5 - Enforcement:** DOCUMENTED
- ✅ Enforcement architecture documented
- ✅ Write blocking logic documented
- ✅ 8 test cases defined
- ✅ Enforcement matrix created
- ✅ Audit logging documented
- ✅ Error messages documented
- ✅ DbContext coverage documented
- ❌ **BLOCKED:** Cannot execute tests (runtime not functional)

**Prerequisite:** Complete PostgreSQL binary population (see RUNTIME_BOOTSTRAP_FIX.md)

**Next steps:**
1. Populate PostgreSQL binaries
2. Execute test cases 1-8
3. Document actual results
4. Verify all enforcement scenarios work correctly
