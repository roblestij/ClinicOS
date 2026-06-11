# FASE 3 — Especificación Técnica de Arquitectura

**Clasificación:** Documento Técnico  
**Audiencia:** Arquitectos, Desarrolladores  
**Fecha:** 2026-06-07  
**Versión:** 1.0

---

## 📑 Tabla de Contenidos

1. [Descripción de Arquitectura](#descripción-de-arquitectura)
2. [Patrones de Diseño](#patrones-de-diseño)
3. [Interfaces y Contratos](#interfaces-y-contratos)
4. [Flujos Detallados](#flujos-detallados)
5. [Seguridad y Validación](#seguridad-y-validación)
6. [Manejo de Errores](#manejo-de-errores)
7. [Consideraciones de Performance](#consideraciones-de-performance)

---

## Descripción de Arquitectura

### Capas de Aplicación

```
┌─────────────────────────────────────────────────────────┐
│         Presentación (WPF Views & ViewModels)           │
│  SplashWindow, NodeBlockedWindow, MainWindow, Pages    │
└────────────────┬────────────────────────────────────────┘
                 │ Inyección de Dependencias
┌────────────────▼────────────────────────────────────────┐
│     Aplicación (Services & Validators)                   │
│  AuthService, ComplianceManager, UserService           │
└────────────────┬────────────────────────────────────────┘
                 │ Interfaces de dominio
┌────────────────▼────────────────────────────────────────┐
│   Infraestructura (Implementaciones concretas)          │
│  SecondaryNodeAuthService, LicenseService, Guards      │
└────────────────┬────────────────────────────────────────┘
                 │ EF Core DbContext
┌────────────────▼────────────────────────────────────────┐
│  Base de Datos (PostgreSQL)                             │
│  AuthorizedEquipment, AuthorizedPersonnel, Licenses    │
└─────────────────────────────────────────────────────────┘
```

### Modelo de Dominio

```
User
  ├─ Id (UUID)
  ├─ Username
  ├─ PasswordHash
  ├─ Role ("ADMIN", "DOCTOR", "STAFF")
  ├─ IsActive
  └─ LastLogin

AuthorizedPersonnel
  ├─ Id
  ├─ UserId (FK → User)
  ├─ LicenseNumber
  ├─ SpecialtyCode
  ├─ IsActive
  ├─ ExpiryDate
  └─ AuthorizationDate

AuthorizedEquipment
  ├─ Id
  ├─ HardwareIdentifierHash (Unique)
  ├─ EquipmentName
  ├─ IsActive
  ├─ ExpiryDate
  ├─ AuthorizationDate
  └─ FacilityId (FK → Facility)

LicenseInfo
  ├─ Id
  ├─ Status (Active, Expired, Invalid)
  ├─ AccessLevel (ReadOnly, ReadWrite)
  ├─ Role (Admin, User)      ← NUEVO
  ├─ StatusReason
  └─ ExpiryDate
```

---

## Patrones de Diseño

### 1. Repository Pattern

**Propósito:** Abstraer acceso a datos

**Implementación:**
```csharp
public interface IRepository<T> where T : class
{
    Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate);
    Task<int> CountAsync(Expression<Func<T, bool>> predicate);
    Task AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task RemoveAsync(T entity);
}
```

**Uso:**
```csharp
var authorizedEquipment = await _repository<AuthorizedEquipment>()
    .FirstOrDefaultAsync(e => e.HardwareIdentifierHash == hwid && e.IsActive);
```

### 2. Service Locator Pattern (via DI)

**Propósito:** Resolver dependencias en tiempo de ejecución

**Implementación:**
```csharp
private readonly ISecondaryNodeAuthenticationService _nodeAuthService;

public SplashWindow()
{
    _nodeAuthService = App.ServiceProvider
        .GetRequiredService<ISecondaryNodeAuthenticationService>();
}
```

### 3. Guard Pattern

**Propósito:** Verificar precondiciones antes de operaciones

**Implementación:**
```csharp
public class AdminModuleGuard : IAdminModuleGuard
{
    public bool CanAccessAdminModule(LicenseInfo license)
    {
        Guard.NotNull(license, nameof(license));
        Guard.Condition(license.Role == "Admin", "Admin role required");
        Guard.Condition(license.CanWrite, "Write access required");
        return true;
    }
}
```

### 4. Result Pattern

**Propósito:** Retornar estado y datos de operaciones

**Implementación:**
```csharp
public class NodeAuthenticationResult
{
    public bool IsAuthorized { get; set; }
    public string MachineFingerprintHash { get; set; }
    public AuthorizedEquipmentDto? AuthorizedEquipment { get; set; }
    public string? DenialReason { get; set; }
    public bool BlockStartup { get; set; }
}
```

### 5. Strategy Pattern

**Propósito:** Diferentes estrategias de validación

**Ejemplo:**
```csharp
// Estrategia 1: Validación de HWID para nodos LAN
var hwid = GetCurrentMachineHwid();
var authorized = await ValidateHwidAsync(hwid);

// Estrategia 2: Validación de licencia
var license = await ValidateLicenseAsync();

// Estrategia 3: Validación de rol y permisos
if (license.Role != "Admin") throw new UnauthorizedAccessException();
```

---

## Interfaces y Contratos

### ISecondaryNodeAuthenticationService

**Responsabilidad:** Autenticar nodos secundarios en implementaciones LAN

**Definición:**
```csharp
public interface ISecondaryNodeAuthenticationService
{
    /// <summary>
    /// Autentica el nodo actual validando su HWID.
    /// </summary>
    Task<NodeAuthenticationResult> AuthenticateNodeAsync();

    /// <summary>
    /// Obtiene el identificador único de hardware del equipo actual.
    /// </summary>
    string GetCurrentMachineHwid();

    /// <summary>
    /// Bloquea el nodo no autorizado mostrando pantalla de bloqueo.
    /// </summary>
    void BlockUnauthorizedNode(string hwid);
}
```

**Implementación:**
```csharp
public sealed class SecondaryNodeAuthenticationService : ISecondaryNodeAuthenticationService
{
    private readonly ClinicDbContext _dbContext;
    private readonly IHardwareIdentifier _hardwareId;

    public SecondaryNodeAuthenticationService(
        ClinicDbContext dbContext,
        IHardwareIdentifier hardwareId)
    {
        _dbContext = dbContext;
        _hardwareId = hardwareId;
    }

    public async Task<NodeAuthenticationResult> AuthenticateNodeAsync()
    {
        var result = new NodeAuthenticationResult();
        string hwid = GetCurrentMachineHwid();
        result.MachineFingerprintHash = hwid;

        // Validar que HWID no esté vacío
        if (string.IsNullOrEmpty(hwid))
        {
            result.IsAuthorized = false;
            result.DenialReason = "No se pudo determinar el identificador de hardware";
            result.BlockStartup = true;
            return result;
        }

        // Buscar en base de datos
        var authorizedEquipment = await _dbContext.AuthorizedEquipment
            .AsNoTracking()
            .FirstOrDefaultAsync(e => 
                e.HardwareIdentifierHash == hwid && 
                e.IsActive &&
                (e.ExpiryDate == null || e.ExpiryDate > DateTime.UtcNow));

        if (authorizedEquipment == null)
        {
            result.IsAuthorized = false;
            result.DenialReason = $"Equipo no autorizado. HWID: {hwid}";
            result.BlockStartup = true;
            return result;
        }

        // Éxito
        result.IsAuthorized = true;
        result.AuthorizedEquipment = new AuthorizedEquipmentDto
        {
            HardwareIdentifierHash = authorizedEquipment.HardwareIdentifierHash,
            EquipmentName = authorizedEquipment.EquipmentName,
            AuthorizationDate = authorizedEquipment.AuthorizationDate
        };

        return result;
    }

    public string GetCurrentMachineHwid()
    {
        return _hardwareId.GetMachineIdentifier();
    }

    public void BlockUnauthorizedNode(string hwid)
    {
        var result = new NodeAuthenticationResult
        {
            IsAuthorized = false,
            MachineFingerprintHash = hwid,
            DenialReason = "Este equipo no está autorizado",
            BlockStartup = true
        };

        var blockedWindow = new NodeBlockedWindow(result);
        blockedWindow.ShowDialog();
    }
}
```

### IAdminModuleGuard

**Responsabilidad:** Validar acceso a funciones administrativas

**Definición:**
```csharp
public interface IAdminModuleGuard
{
    bool CanAccessAdminModule(LicenseInfo license);
    string GetAccessDenialReason(LicenseInfo license);
}
```

**Implementación:**
```csharp
public class AdminModuleGuard : IAdminModuleGuard
{
    public bool CanAccessAdminModule(LicenseInfo license)
    {
        // Validaciones en orden
        if (license == null) return false;
        if (license.Role != "Admin") return false;
        if (!license.CanWrite) return false;

        return true;
    }

    public string GetAccessDenialReason(LicenseInfo license)
    {
        if (license == null)
            return "Licencia no disponible";

        if (license.Role != "Admin")
            return $"Se requiere rol de administrador. Rol actual: {license.Role}";

        if (!license.CanWrite)
            return "Se requiere acceso de lectura-escritura a la licencia";

        return "Acceso a módulo de administración denegado";
    }
}
```

### IComplianceChecker

**Responsabilidad:** Verificar cumplimiento de requisitos regulatorios

**Definición:**
```csharp
public interface IComplianceChecker
{
    Task<bool> HasRegisteredPersonnelAsync();
    Task<int> GetPersonnelCountAsync();
    Task<ComplianceStatusDto> GetComplianceStatusAsync();
}
```

**Implementación:**
```csharp
public class ComplianceChecker : IComplianceChecker
{
    private readonly IRepository<AuthorizedPersonnel> _personnelRepository;
    private readonly IEquipmentAuthorizationService _equipmentService;

    public async Task<bool> HasRegisteredPersonnelAsync()
    {
        var count = await _personnelRepository.CountAsync(p =>
            p.IsActive &&
            (p.ExpiryDate == null || p.ExpiryDate > DateTime.UtcNow));

        return count > 0;
    }

    public async Task<int> GetPersonnelCountAsync()
    {
        return await _personnelRepository.CountAsync(p =>
            p.IsActive &&
            (p.ExpiryDate == null || p.ExpiryDate > DateTime.UtcNow));
    }

    public async Task<ComplianceStatusDto> GetComplianceStatusAsync()
    {
        var personnelCount = await GetPersonnelCountAsync();
        var equipmentStatus = await _equipmentService.GetAuthorizedEquipmentCountAsync();

        return new ComplianceStatusDto
        {
            RegisteredPersonnelCount = personnelCount,
            AuthorizedEquipmentCount = equipmentStatus.authorized,
            TotalEquipmentCapacity = equipmentStatus.total,
            IsCompliant = personnelCount > 0 && equipmentStatus.authorized > 0
        };
    }
}
```

---

## Flujos Detallados

### Flujo 1: Startup de Aplicación (Secuencia)

```
1. App.OnStartup()
   └─ AppDomain.UnhandledException += handler
   
2. ConfigureServices()
   ├─ Setup Serilog logging
   ├─ Build IConfiguration from appsettings.json
   ├─ Initialize SecureCredentialService
   ├─ Setup dependency injection container:
   │  ├─ Database services (DbContext, repositories)
   │  ├─ License services
   │  ├─ Compliance services
   │  ├─ Authentication services
   │  ├─ ViewModels
   │  └─ UI services
   └─ ServiceProvider = services.BuildServiceProvider()

3. InitializeComplianceAndLicenseAsync()
   ├─ ComplianceManager.InitializeForRegion()
   ├─ LicenseBootstrapper.InitializeLicenseAsync()
   │  ├─ Validate license signature (RSA-4096)
   │  ├─ Check expiration date
   │  └─ Set Role = "Admin" or "User"
   └─ DeploymentModeService.SetLicenseMode()

4. InitializeDatabaseAsync()
   ├─ DbContext.Database.MigrateAsync()
   ├─ Check if read-only mode
   └─ DemoDataSeeder.SeedIfEmptyAsync() if demo

5. InitializeSystemClockMonitorAsync()
   └─ Start clock tampering detection

6. ShowSplashScreen()
   └─ SplashWindow.Show()
```

### Flujo 2: SplashWindow Startup (Detallado)

```
1. SplashWindow.OnLoaded()
   
2. Inyectar servicios:
   _readOnlyModeService = GetService<IReadOnlyModeService>()
   _licenseService = GetService<ILicenseService>()
   _secondaryNodeAuthService = GetService<ISecondaryNodeAuthenticationService>()

3. Llamar AuthenticateNodeAsync()
   ├─ GetCurrentMachineHwid()
   │  └─ IHardwareIdentifier.GetMachineIdentifier()
   │     ├─ Read CPU serial + Motherboard serial
   │     └─ Hash = SHA256(CPU + MB + MAC address)
   │
   ├─ Query: SELECT * FROM AuthorizedEquipment
   │         WHERE HardwareIdentifierHash = @hwid
   │         AND IsActive = true
   │         AND (ExpiryDate IS NULL OR ExpiryDate > NOW())
   │
   └─ Return NodeAuthenticationResult

4. Evaluar resultado:
   
   If NOT authorized AND blockStartup:
   ├─ Log "NODE_AUTHENTICATION_FAILED"
   ├─ Create NodeBlockedWindow(authResult)
   ├─ blockedWindow.ShowDialog() [Modal blocking]
   └─ Application.Current.Shutdown()

   If authorized:
   ├─ Continuar con ValidateLicenseAsync()
   │  ├─ LicenseService.ValidateCurrentMachineAsync()
   │  ├─ Check license.CanWrite
   │  └─ Set IsReadOnlyMode accordingly
   │
   └─ ShowMainWindow()
      └─ MainWindow.Show()
```

### Flujo 3: Login del Usuario (AuthService)

```
1. User.AuthView.LoginButton.Click()
   └─ AuthService.LoginAsync(new LoginDto { Username, Password })

2. Validate secondary node (LAN only):
   ├─ var authResult = await _secondaryNodeAuthService.AuthenticateNodeAsync()
   ├─ if (!authResult.IsAuthorized && _readOnlyModeService.RequiresLicense)
   │  ├─ Log "LOGIN_BLOCKED" with reason
   │  └─ Return AuthResultDto { Success = false, Error = denial reason }
   └─ [Continue if authorized OR not requiring license]

3. Validate license:
   ├─ if (_readOnlyModeService.RequiresLicense && !secondaryNodeAuthorized)
   │  ├─ var license = await _licenseService.ValidateCurrentMachineAsync()
   │  └─ if (!license.CanWrite)
   │     ├─ Log "LOGIN_BLOCKED" with reason
   │     └─ Return AuthResultDto { Success = false }
   └─ [Continue]

4. Check admin existence:
   ├─ var adminExists = await _unitOfWork.Repository<User>()
   │                      .FindAsync(u => u.Role == "ADMIN" && u.IsActive)
   └─ if (!adminExists)
      ├─ Log "LOGIN_BLOCKED"
      └─ Return error

5. Check authorized personnel:
   ├─ if (!await _authorizedPersonnelService.AnyAsync())
   │  ├─ Log "LOGIN_BLOCKED"
   │  └─ Return error
   └─ [Continue]

6. Find and authenticate user:
   ├─ var users = await _unitOfWork.Repository<User>()
   │                    .FindAsync(u => u.Username == dto.Username && u.IsActive)
   ├─ var user = users.FirstOrDefault()
   ├─ if (user == null)
   │  ├─ Log "LOGIN_FAILED"
   │  └─ Return error
   └─ [Continue]

7. Verify password:
   ├─ if (!Pbkdf2PasswordHasher.VerifyPassword(password, user.PasswordHash))
   │  ├─ Log "LOGIN_FAILED"
   │  └─ Return error
   └─ [Continue]

8. Validate user authorization:
   ├─ if (!await _authorizedPersonnelService.ValidateUserAuthorizationAsync(user.Id))
   │  ├─ Log "LOGIN_FAILED"
   │  └─ Return error
   └─ [Continue]

9. Update last login:
   ├─ if (!_accessPolicy.IsReadOnly)
   │  ├─ user.LastLogin = DateTime.UtcNow
   │  ├─ await _unitOfWork.Repository<User>().UpdateAsync(user)
   │  └─ await _unitOfWork.SaveChangesAsync()
   └─ [In read-only mode, skip]

10. Return success:
    ├─ Log "LOGIN_SUCCESS"
    └─ Return AuthResultDto
       {
           Success = true,
           User = new UserDto { Id, Username, Email, Role, Permissions },
           ExpiresAt = DateTime.UtcNow.AddHours(8)
       }
```

### Flujo 4: Acceso a Módulo Admin

```
1. User clicks on Admin Module/Feature
   └─ MainViewModel.OpenAdminModule()

2. Guard check:
   ├─ var license = _licenseService.GetCurrentLicense()
   └─ if (!_adminModuleGuard.CanAccessAdminModule(license))
      ├─ reason = _adminModuleGuard.GetAccessDenialReason(license)
      ├─ MessageBox.Show(reason)
      └─ Return (do not open admin module)

3. Compliance check:
   ├─ var status = await _complianceChecker.GetComplianceStatusAsync()
   └─ if (!status.IsCompliant)
      ├─ MessageBox.Show("Equipo o personal no autorizado")
      └─ Return

4. Grant access:
   └─ NavigationService.Navigate(AdminModule)
```

---

## Seguridad y Validación

### Validación de HWID

**Objetivo:** Identificar unívocamente un equipo

**Implementación:**
```csharp
public string GetMachineIdentifier()
{
    // 1. Obtener identificadores de hardware
    var cpuSerial = GetCpuSerialNumber();
    var mbSerial = GetMotherboardSerialNumber();
    var macAddress = GetPrimaryMacAddress();

    // 2. Concatenar
    var hardwareString = $"{cpuSerial}:{mbSerial}:{macAddress}";

    // 3. Hash con SHA256
    using (var sha256 = SHA256.Create())
    {
        var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(hardwareString));
        return Convert.ToHexString(hashBytes);
    }
}
```

**Almacenamiento:**
```sql
-- En AuthorizedEquipment
HardwareIdentifierHash: VARCHAR(64) -- SHA256 hash en hex
```

### Validación de Rol de Licencia

**Objetivo:** Diferenciación clara entre Admin y User

**Implementación:**
```csharp
// En LicenseService.cs
if (license != null && license.Status == LicenseStatus.Active)
{
    // Licencia activa = Admin
    licenseInfo.Role = "Admin";
    licenseInfo.AccessLevel = DataAccessLevel.ReadWrite;
}
else
{
    // Licencia no activa = User (solo lectura)
    licenseInfo.Role = "User";
    licenseInfo.AccessLevel = DataAccessLevel.ReadOnly;
}
```

### Validación de Cumplimiento

**Objeto:** Verificar precondiciones regulatorias

**Implementación:**
```csharp
public async Task<bool> IsComplianceCheckPassedAsync()
{
    // 1. Personal registrado
    var hasPersonnel = await _complianceChecker.HasRegisteredPersonnelAsync();
    if (!hasPersonnel)
        throw new ComplianceException("Sin personal médico registrado");

    // 2. Equipos autorizados
    var (authorized, total) = await _equipmentService
        .GetAuthorizedEquipmentCountAsync();
    if (authorized == 0)
        throw new ComplianceException("Sin equipos autorizados");

    // 3. Todo bien
    return true;
}
```

---

## Manejo de Errores

### Niveles de Error

| Nivel | Escenario | Acción |
|-------|-----------|--------|
| **CRITICAL** | HWID no detectado | Bloquear startup |
| **CRITICAL** | Licencia inválida | Bloquear admin |
| **WARNING** | Personal sin autorizar | Permitir lectura |
| **INFO** | Login exitoso | Log |
| **DEBUG** | Query a BD | Trace |

### Estrategia de Manejo

```csharp
try
{
    var authResult = await _secondaryNodeAuthService.AuthenticateNodeAsync();
    if (!authResult.IsAuthorized)
    {
        if (authResult.BlockStartup)
        {
            _logger.LogCritical("Node authentication failed: {Reason}",
                authResult.DenialReason);
            ShowBlockedWindow(authResult);
            Shutdown();
        }
        else
        {
            _logger.LogWarning("Node authentication warning: {Reason}",
                authResult.DenialReason);
            // Permitir continuar en modo lectura
        }
    }
}
catch (Exception ex)
{
    _logger.LogError(ex, "Unexpected error during node authentication");
    _exceptionHandler.HandleAsync(ex, "Node authentication failure");
    Shutdown();
}
```

---

## Consideraciones de Performance

### Optimizaciones Implementadas

1. **Query de Base de Datos**
   ```csharp
   // Usar AsNoTracking para queries de solo lectura
   var equipment = await _dbContext.AuthorizedEquipment
       .AsNoTracking()
       .FirstOrDefaultAsync(e => e.HardwareIdentifierHash == hwid);
   ```

2. **Índices de Base de Datos**
   ```sql
   CREATE INDEX idx_authorized_equipment_hwid 
       ON AuthorizedEquipment(HardwareIdentifierHash)
       WHERE IsActive = true;
       
   CREATE INDEX idx_authorized_personnel_user_id 
       ON AuthorizedPersonnel(UserId)
       WHERE IsActive = true;
   ```

3. **Caching de HWID**
   ```csharp
   private string? _cachedHwid;
   
   public string GetCurrentMachineHwid()
   {
       if (_cachedHwid != null)
           return _cachedHwid;
       
       _cachedHwid = _hardwareId.GetMachineIdentifier();
       return _cachedHwid;
   }
   ```

4. **Async/Await**
   ```csharp
   // No bloquear UI
   public async Task<AuthResultDto> LoginAsync(LoginDto dto)
   {
       // Todas las operaciones I/O son async
       var authResult = await _nodeAuthService.AuthenticateNodeAsync();
       var license = await _licenseService.ValidateCurrentMachineAsync();
       // ...
   }
   ```

### Limitaciones y Trade-offs

| Decisión | Beneficio | Costo |
|----------|-----------|-------|
| HWID basado en hardware | Difícil de falsificar | No cambiable sin recalcular |
| Validación en startup | Seguridad temprana | Retraso en startup |
| Base de datos centralizada | Source of truth | Requiere conectividad |
| Async all the way | UI responsivo | Más código async |

---

## Extensibilidad Futura

### Puntos de Extensión

1. **Estrategias de Identificación**
   ```csharp
   public interface IHardwareIdentificationStrategy
   {
       string GetIdentifier();
   }
   
   // Implementaciones:
   // - HwidBasedStrategy (actual)
   // - MacAddressBasedStrategy
   // - BiosSerialBasedStrategy
   ```

2. **Validadores de Autorización**
   ```csharp
   public interface IAuthorizationValidator
   {
       Task<bool> IsAuthorizedAsync(string hwid);
   }
   
   // Implementaciones:
   // - DatabaseValidator (actual)
   // - LdapValidator
   // - ActiveDirectoryValidator
   ```

3. **Politicas de Expiración**
   ```csharp
   public interface IExpirationPolicy
   {
       bool IsExpired(AuthorizedEquipment equipment);
   }
   ```

---

**Documento Técnico Preparado:** 2026-06-07  
**Versión:** 1.0  
**Clasificación:** TÉCNICO
