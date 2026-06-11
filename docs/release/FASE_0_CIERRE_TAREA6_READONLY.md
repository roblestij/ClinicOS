# FASE 0 - TAREA 6: ReadOnly

## Objective

Validar:
- Demo
- Licencia inválida
- Licencia degradada

Entregable: Matriz de comportamiento.

---

## ReadOnly Mode Architecture

### ReadOnlyModeService

**Location:** `src\Infrastructure\Security\ReadOnlyModeService.cs`

**Purpose:** Provides read-only mode status and reason based on license state.

**Implementation:**
```csharp
public sealed class ReadOnlyModeService : IReadOnlyModeService
{
    private readonly IRuntimeAccessPolicy _runtimeAccessPolicy;

    public ReadOnlyModeService(IRuntimeAccessPolicy runtimeAccessPolicy)
    {
        _runtimeAccessPolicy = runtimeAccessPolicy;
    }

    public bool IsReadOnlyMode => _runtimeAccessPolicy.IsReadOnly;
    public string Reason => _runtimeAccessPolicy.Reason;
}
```

**Delegates to:** `IRuntimeAccessPolicy` (implemented by LicenseService)

---

## IRuntimeAccessPolicy Implementation

**From LicenseService.cs:**
```csharp
public bool IsReadOnly => !Current.CanWrite || Current.Status == LicenseStatus.Expired || Current.Status == LicenseStatus.Revoked;

public SystemAccessState AccessState => IsReadOnly ? SystemAccessState.ReadOnly : SystemAccessState.Active;

public string Reason => Current.StatusReason;
```

**ReadOnly conditions (OR logic):**
1. `!Current.CanWrite` - License doesn't allow write
2. `Current.Status == LicenseStatus.Expired` - License expired
3. `Current.Status == LicenseStatus.Revoked` - License revoked

**Any true = ReadOnly mode active**

---

## UI Integration

### MainWindow Banner

**Location:** `src\Presentation\UI\Views\MainWindow.xaml.cs`

```csharp
private void ApplyReadOnlyMode()
{
    if (!_readOnlyModeService.IsReadOnlyMode)
        return;

    ReadOnlyBanner.Visibility = Visibility.Visible;
    ReadOnlyBannerText.Text = string.IsNullOrWhiteSpace(_readOnlyModeService.Reason)
        ? "Modo Solo Lectura Activo por Expiración"
        : $"Modo Solo Lectura Activo por Expiración. {_readOnlyModeService.Reason}";
    ReadOnlyUiGuard.Apply(this, _readOnlyModeService);
}
```

**Behavior:**
- Banner visible when IsReadOnlyMode = true
- Banner shows reason from license
- ReadOnlyUiGuard disables editing controls

### ReadOnlyUiGuard

**Location:** `src\Presentation\UI\Services\ReadOnlyUiGuard.cs`

**Purpose:** Recursively disables editing controls in read-only mode.

**Disabled control types:**
- TextBox
- ComboBox
- DatePicker
- Button (except navigation/logout)
- CheckBox
- RadioButton

**Allowed controls:**
- Navigation controls
- Logout button
- Read-only displays

### ReadOnlyModeBehavior

**Location:** `src\Presentation\UI\Behaviors\ReadOnlyModeBehavior.cs`

**Purpose:** Behavior that intercepts mouse and keyboard events in read-only mode.

**Behavior:**
- Intercepts PreviewMouseDown
- Intercepts KeyDown
- Shows dialog when edit attempted
- Prevents edit operations

### ReadOnlyModeProperty

**Location:** `src\Presentation\UI\Attached\ReadOnlyModeProperty.cs`

**Purpose:** Attached property that disables controls in read-only mode.

**Behavior:**
- Sets IsEnabled = false
- Sets Opacity = 0.6
- Applied to controls with ReadOnlyModeProperty attached

---

## ReadOnly Behavior Matrix

### Scenario 1: Demo Mode

**Preconditions:**
- DEMO_VERSION compilation flag set
- No license file or demo license

**Expected Behavior:**
- [ ] IsReadOnlyMode == true
- [ ] Reason indicates demo mode
- [ ] ReadOnlyBanner visible
- [ ] Banner text: "Modo Demo - Solo Lectura"
- [ ] All editing controls disabled
- [ ] Navigation controls enabled
- [ ] Logout button enabled
- [ ] Read operations allowed
- [ ] Write operations blocked at UI level
- [ ] Write operations blocked at DB level (LicenseValidationInterceptor)
- [ ] Attempted edits show dialog: "Modo Demo - Solo Lectura"
- [ ] Data cannot be modified
- [ ] Data can be viewed

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Scenario 2: Invalid License (Missing)

**Preconditions:**
- No license file
- Not in demo mode

**Expected Behavior:**
- [ ] IsReadOnlyMode == true
- [ ] Reason: "No se encontro un archivo ClinicOS.key valido para esta maquina."
- [ ] ReadOnlyBanner visible
- [ ] Banner text includes reason
- [ ] All editing controls disabled
- [ ] Navigation controls enabled
- [ ] Logout button enabled
- [ ] Read operations allowed
- [ ] Write operations blocked at UI level
- [ ] Write operations blocked at DB level
- [ ] Attempted edits show dialog
- [ ] Data cannot be modified
- [ ] Data can be viewed

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Scenario 3: Invalid License (InvalidSignature)

**Preconditions:**
- License file with invalid signature (V1 certificate)
- Not in demo mode

**Expected Behavior:**
- [ ] IsReadOnlyMode == true
- [ ] Reason: "La firma digital del archivo .key no es valida."
- [ ] ReadOnlyBanner visible
- [ ] Banner text includes reason
- [ ] All editing controls disabled
- [ ] Navigation controls enabled
- [ ] Logout button enabled
- [ ] Read operations allowed
- [ ] Write operations blocked at UI level
- [ ] Write operations blocked at DB level
- [ ] Attempted edits show dialog
- [ ] Data cannot be modified
- [ ] Data can be viewed

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Scenario 4: Invalid License (HardwareMismatch)

**Preconditions:**
- License file with mismatched HWID
- Not in demo mode

**Expected Behavior:**
- [ ] IsReadOnlyMode == true
- [ ] Reason: "El archivo .key pertenece a otra maquina."
- [ ] ReadOnlyBanner visible
- [ ] Banner text includes reason
- [ ] All editing controls disabled
- [ ] Navigation controls enabled
- [ ] Logout button enabled
- [ ] Read operations allowed
- [ ] Write operations blocked at UI level
- [ ] Write operations blocked at DB level
- [ ] Attempted edits show dialog
- [ ] Data cannot be modified
- [ ] Data can be viewed

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Scenario 5: Expired License

**Preconditions:**
- License file with expiration date in the past
- Not in demo mode

**Expected Behavior:**
- [ ] IsReadOnlyMode == true
- [ ] Reason: "Licencia expirada el {date}. Modo solo lectura activo."
- [ ] ReadOnlyBanner visible
- [ ] Banner text: "Modo Solo Lectura Activo por Expiración. {reason}"
- [ ] All editing controls disabled
- [ ] Navigation controls enabled
- [ ] Logout button enabled
- [ ] Read operations allowed
- [ ] Write operations blocked at UI level
- [ ] Write operations blocked at DB level
- [ ] Attempted edits show dialog
- [ ] Data cannot be modified
- [ ] Data can be viewed
- [ ] Pending license activation attempted (if available)

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Scenario 6: Revoked License

**Preconditions:**
- License file with Revoked = true
- Not in demo mode

**Expected Behavior:**
- [ ] IsReadOnlyMode == true
- [ ] Reason: "La licencia fue marcada como revocada."
- [ ] ReadOnlyBanner visible
- [ ] Banner text includes reason
- [ ] All editing controls disabled
- [ ] Navigation controls enabled
- [ ] Logout button enabled
- [ ] Read operations allowed
- [ ] Write operations blocked at UI level
- [ ] Write operations blocked at DB level
- [ ] Attempted edits show dialog
- [ ] Data cannot be modified
- [ ] Data can be viewed

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Scenario 7: Degraded License (Server Unreachable)

**Preconditions:**
- Valid license file
- License server unreachable
- Degraded mode active

**Expected Behavior:**
- [ ] IsReadOnlyMode == true (if degraded mode blocks writes)
- [ ] Reason: Server validation failure message
- [ ] ReadOnlyBanner visible (if IsReadOnlyMode = true)
- [ ] All editing controls disabled (if IsReadOnlyMode = true)
- [ ] Navigation controls enabled
- [ ] Logout button enabled
- [ ] Read operations allowed
- [ ] Write operations blocked at DB level (LicenseValidationService.CanWrite = false)
- [ ] Attempted edits show dialog
- [ ] Data cannot be modified
- [ ] Data can be viewed

**Note:** Degraded mode behavior depends on ILicenseValidationService implementation. May allow writes in some scenarios.

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Scenario 8: Valid License (Active)

**Preconditions:**
- Valid license file
- License status: Active
- Access level: ReadWrite
- Not expired
- Not revoked
- Not in demo mode

**Expected Behavior:**
- [ ] IsReadOnlyMode == false
- [ ] ReadOnlyBanner NOT visible
- [ ] All editing controls enabled
- [ ] Navigation controls enabled
- [ ] Logout button enabled
- [ ] Read operations allowed
- [ ] Write operations allowed at UI level
- [ ] Write operations allowed at DB level
- [ ] Data can be modified
- [ ] Data can be viewed

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Scenario 9: Clock Tampered

**Preconditions:**
- Valid license file
- System clock rolled back
- Clock tampering detected

**Expected Behavior:**
- [ ] IsReadOnlyMode == true
- [ ] Reason: "Se detecto retroceso del reloj del sistema. Ultima ejecucion confiable: {date}."
- [ ] ReadOnlyBanner visible
- [ ] Banner text includes reason
- [ ] All editing controls disabled
- [ ] Navigation controls enabled
- [ ] Logout button enabled
- [ ] Read operations allowed
- [ ] Write operations blocked at UI level
- [ ] Write operations blocked at DB level (CanWrite = false due to IsClockTampered)
- [ ] Attempted edits show dialog
- [ ] Data cannot be modified
- [ ] Data can be viewed

**Actual Results:** _BLOCKED - Runtime not functional_

---

### Scenario 10: Device Limit Exceeded

**Preconditions:**
- License with device limit
- More devices activated than allowed

**Expected Behavior:**
- [ ] IsReadOnlyMode == true
- [ ] Reason: "MaxHwidLimit superado. Esta terminal no esta autorizada para escribir o sincronizar en LAN. Limite: {limit}."
- [ ] ReadOnlyBanner visible
- [ ] Banner text includes reason
- [ ] All editing controls disabled
- [ ] Navigation controls enabled
- [ ] Logout button enabled
- [ ] Read operations allowed
- [ ] Write operations blocked at UI level
- [ ] Write operations blocked at DB level
- [ ] Attempted edits show dialog
- [ ] Data cannot be modified
- [ ] Data can be viewed

**Actual Results:** _BLOCKED - Runtime not functional_

---

## Comprehensive Behavior Matrix

| Scenario | License Status | IsReadOnlyMode | Banner Visible | Edit Controls | Read Allowed | Write Allowed (UI) | Write Allowed (DB) |
|----------|----------------|---------------|---------------|---------------|--------------|-------------------|-------------------|
| Demo Mode | Missing/Demo | ✅ true | ✅ Yes | ❌ Disabled | ✅ Yes | ❌ No | ❌ No |
| Missing License | Missing | ✅ true | ✅ Yes | ❌ Disabled | ✅ Yes | ❌ No | ❌ No |
| Invalid Signature | InvalidSignature | ✅ true | ✅ Yes | ❌ Disabled | ✅ Yes | ❌ No | ❌ No |
| Hardware Mismatch | HardwareMismatch | ✅ true | ✅ Yes | ❌ Disabled | ✅ Yes | ❌ No | ❌ No |
| Expired License | Expired | ✅ true | ✅ Yes | ❌ Disabled | ✅ Yes | ❌ No | ❌ No |
| Revoked License | Revoked | ✅ true | ✅ Yes | ❌ Disabled | ✅ Yes | ❌ No | ❌ No |
| Degraded Mode | Active | ❓ Depends | ❓ Depends | ❓ Depends | ✅ Yes | ❌ No | ❌ No |
| Valid License | Active | ❌ false | ❌ No | ✅ Enabled | ✅ Yes | ✅ Yes | ✅ Yes |
| Clock Tampered | ClockTampered | ✅ true | ✅ Yes | ❌ Disabled | ✅ Yes | ❌ No | ❌ No |
| Device Limit Exceeded | ReadOnly | ✅ true | ✅ Yes | ❌ Disabled | ✅ Yes | ❌ No | ❌ No |

---

## UI Control Behavior in ReadOnly Mode

### Disabled Controls
- [ ] TextBox - IsEnabled = false, Opacity = 0.6
- [ ] ComboBox - IsEnabled = false, Opacity = 0.6
- [ ] DatePicker - IsEnabled = false, Opacity = 0.6
- [ ] Button (edit actions) - IsEnabled = false
- [ ] CheckBox - IsEnabled = false, Opacity = 0.6
- [ ] RadioButton - IsEnabled = false, Opacity = 0.6

### Enabled Controls
- [ ] NavigationView - Always enabled
- [ ] Logout button - Always enabled
- [ ] Read-only TextBlocks - Always enabled
- [ ] DataGrid (read-only) - Enabled for viewing
- [ ] ListView (read-only) - Enabled for viewing

### Dialog Behavior
- [ ] Attempted edit shows dialog
- [ ] Dialog title: "Modo Demo - Solo Lectura" (or similar)
- [ ] Dialog message: Reason from ReadOnlyModeService
- [ ] Dialog has OK button only
- [ ] Dialog blocks further interaction until dismissed

---

## ViewModel Integration

### ViewModels with ReadOnlyMode property

**OrderAlertViewModel:**
```csharp
private bool _isReadOnlyMode = false;

public bool IsReadOnlyMode
{
    get => _isReadOnlyMode;
    set => SetProperty(ref _isReadOnlyMode, value);
}

private async Task AcknowledgeAlertAsync()
{
    if (IsReadOnlyMode)
    {
        StatusMessage = "Modo solo lectura: No se permiten acciones de modificación.";
        return;
    }
    // ... proceed with acknowledgment
}
```

**AuditViewModel:**
```csharp
private bool _isReadOnlyMode = false;

public bool IsReadOnlyMode
{
    get => _isReadOnlyMode;
    set => SetProperty(ref _isReadOnlyMode, value);
}

private async Task GenerateReportAsync()
{
    if (IsReadOnlyMode)
    {
        StatusMessage = "Modo solo lectura: No se permite generación de reportes.";
        return;
    }
    // ... proceed with report generation
}
```

**Validation:**
- [ ] ViewModels check IsReadOnlyMode before write operations
- [ ] Status message displayed when write blocked
- [ ] Operation cancelled when in read-only mode
- [ ] No exception thrown (graceful handling)

---

## Refresh Mechanism

**Refresh() method:**
```csharp
public void Refresh()
{
    // Triggers StateChanged event
    // UI components re-evaluate IsReadOnlyMode
}
```

**Called when:**
- License imported (SplashWindow.xaml.cs)
- License validated with PIN (SplashWindow.xaml.cs)
- License status changes (App.xaml.cs)

**Validation:**
- [ ] Refresh() called after license import
- [ ] Refresh() called after PIN validation
- [ ] Refresh() called during startup
- [ ] StateChanged event fires
- [ ] UI updates banner visibility
- [ ] UI updates control states

---

## Status

**TAREA 6 - ReadOnly:** DOCUMENTED
- ✅ ReadOnly mode architecture documented
- ✅ UI integration documented
- ✅ 10 behavior scenarios defined
- ✅ Comprehensive behavior matrix created
- ✅ UI control behavior documented
- ✅ ViewModel integration documented
- ✅ Refresh mechanism documented
- ❌ **BLOCKED:** Cannot execute tests (runtime not functional)

**Prerequisite:** Complete PostgreSQL binary population (see RUNTIME_BOOTSTRAP_FIX.md)

**Next steps:**
1. Populate PostgreSQL binaries
2. Execute behavior scenarios 1-10
3. Document actual results
4. Verify read-only mode works correctly in all scenarios
