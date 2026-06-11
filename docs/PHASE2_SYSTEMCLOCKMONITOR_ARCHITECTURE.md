# SystemClockMonitor - Integración en Arquitectura Fase 2

## Resumen

El `SystemClockMonitor` es un servicio **singleton** que:

1. **Monitorea continuamente el ciclo de vida de la licencia** evaluando:
   - Estado actual (`Active`, `InGrace`, `Expired`)
   - Fecha y hora actual contra `ExpiresAtUtc`
   - Período de gracia (30 días después de expiración)

2. **Enforce Reglas Automáticas:**
   - **Regla de Gracia (Read-Only):** Si `DateTime.UtcNow > ExpiresAtUtc` PERO `DateTime.UtcNow < GraceEndDate`, el sistema opera en **modo read-only**.
   - **Regla de Cierre (Lockdown):** Si `DateTime.UtcNow > GraceEndDate`, el sistema invoca **lockdown absoluto**, redirigiendo a pantalla "Licencia Expirada".

3. **Detecta Anti-Manipulación de Tiempo:**
   - Almacena "última fecha conocida de uso" cifrada en `license.state.aes` (usa DPAPI)
   - Al arrancar, si `DateTime.UtcNow < "última fecha conocida"`, detecta fraude temporal
   - Lanza `SecurityException` e invoca lockdown inmediato

## Arquitectura de Clases

### 1. **ISystemClockMonitor** (`src/Core/Application/Interfaces/`)

```csharp
public interface ISystemClockMonitor
{
    // Propiedades
    LicenseExpiryState CurrentExpiryState { get; }
    string StateReason { get; }
    bool IsInLockdown { get; }
    TimeSpan? RemainingGraceTime { get; }

    // Inicialización
    Task InitializeAsync();

    // Eventos
    event EventHandler<LicenseExpiryStateChangedEventArgs>? ExpiryStateChanged;
    event EventHandler<ClockTamperingDetectedEventArgs>? ClockTamperingDetected;
    event EventHandler<LockdownInitiatedEventArgs>? LockdownInitiated;
}
```

**Ciclo de Vida:**
- Se llama `InitializeAsync()` durante el bootstrap (`App.xaml.cs`)
- Inicia loop de monitoreo en background cada 60 segundos
- Evalúa estado y dispara eventos al cambiar

### 2. **ITimeTamperingDetectionService** (`src/Core/Application/Interfaces/`)

```csharp
public interface ITimeTamperingDetectionService
{
    bool DetectTampering(LicenseInfo license);
    Task UpdateLastTrustedRunAsync(LicenseInfo license);
    DateTime? GetLastTrustedRun(LicenseInfo license);
    int ClockSkewGraceMinutes { get; }  // 10 minutos para NTP
}
```

**Protección:**
- Almacena timestamp cifrado en `{LicenseId}.trusted` dentro del directorio de licencias
- Usa `ProtectedData.Protect()` (DPAPI a nivel máquina)
- Detecta si reloj fue retrasado más de 10 minutos

### 3. **LicenseExpiryState** (`src/Core/Domain/Enums/`)

```csharp
public enum LicenseExpiryState
{
    Active = 0,      // Licencia vigente
    InGrace = 1,     // Expirada pero en período de gracia (read-only)
    Expired = 2,     // Lockdown absoluto
    Unknown = -1     // Sin licencia o indeterminado
}
```

### 4. **SystemClockMonitor** (`src/Infrastructure/Services/`)

**Implementación Singleton:**
```csharp
public sealed class SystemClockMonitor : ISystemClockMonitor
{
    private LicenseExpiryState _currentState;
    private CancellationTokenSource _monitoringCts;
    private Task _monitoringTask;

    public async Task InitializeAsync()
    {
        // 1. Evalúa estado inicial
        // 2. Inicia loop de monitoreo (cada 60s)
    }

    private async Task MonitoringLoopAsync(CancellationToken token)
    {
        // Evaluación continua de estado
        // Dispara eventos cuando cambia
    }

    private async Task EvaluateLicenseStateAsync(LicenseInfo license)
    {
        // 1. Detecta manipulación de reloj
        // 2. Evalúa expiración
        // 3. Aplica reglas (grace/lockdown)
    }
}
```

### 5. **TimeTamperingDetectionService** (`src/Infrastructure/Services/`)

**Almacenamiento Cifrado:**
```
{LicenseDirectory}/
├── ClinicOS.key
├── {LicenseId}.trusted  ← Cifrado con DPAPI
└── license.state        ← Estado de licencia
```

**Contenido .trusted (JSON cifrado):**
```json
{
  "licenseId": "lic-xxxxx",
  "lastTrustedRunUtc": "2026-06-07T14:30:00Z",
  "updatedAtUtc": "2026-06-07T14:30:00Z"
}
```

## Integración en DI (`InfrastructureServiceExtensions.cs`)

```csharp
// FASE 2 — Lifecycle Monitoring & Anti-Tampering
var licenseDir = Environment.GetEnvironmentVariable("CLINICOS_LICENSE_DIR");
if (string.IsNullOrWhiteSpace(licenseDir))
{
    licenseDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "SoftwareOS", "ClinicOS", "Licensing");
}

services.AddSingleton<ITimeTamperingDetectionService>(provider =>
    new TimeTamperingDetectionService(licenseDir));
services.AddSingleton<ISystemClockMonitor, SystemClockMonitor>();
```

**Dependencias Inyectadas:**
- `ILicenseService` → Acceso a licencia actual
- `ITimeTamperingDetectionService` → Detección de manipulación
- `IReadOnlyModeService` → Información de modo read-only

## Integración en Bootstrap (`App.xaml.cs`)

### Paso 1: Inicializar después de bootstrap de licencia

En `InitializeComplianceAndLicenseAsync()`:
```csharp
// Después de validación de licencia...
var licenseService = ServiceProvider.GetRequiredService<ILicenseService>();
await licenseService.ValidateCurrentMachineAsync().ConfigureAwait(false);
```

### Paso 2: Crear método `InitializeSystemClockMonitorAsync()`

```csharp
private async Task InitializeSystemClockMonitorAsync()
{
    try
    {
        var monitor = ServiceProvider.GetRequiredService<ISystemClockMonitor>();
        
        // Suscribirse a eventos
        monitor.ExpiryStateChanged += (s, e) =>
        {
            Log.Warning("License state changed: {Previous} → {Current}. Reason: {Reason}",
                e.PreviousState, e.CurrentState, e.Details);
            
            if (e.CurrentState == LicenseExpiryState.InGrace)
            {
                // Mostrar advertencia visual
                ServiceProvider.GetRequiredService<INotificationService>()
                    .NotifyWarning("Licencia en período de gracia. Expirará pronto.");
            }
        };

        monitor.ClockTamperingDetected += (s, e) =>
        {
            Log.Fatal("SECURITY INCIDENT: Clock tampering detected! Expected: {Expected}, Actual: {Actual}",
                e.ExpectedMinimumTime, e.ActualTime);
            // Aplicación entra en lockdown automático
        };

        monitor.LockdownInitiated += (s, e) =>
        {
            Log.Error("System lockdown initiated: {Reason}", e.Reason);
            // Redireccionar a pantalla "Licencia Expirada"
        };

        // Iniciar monitoreo
        await monitor.InitializeAsync();
        Log.Information("SystemClockMonitor initialized successfully");
    }
    catch (Exception ex)
    {
        Log.Error(ex, "Failed to initialize SystemClockMonitor");
        throw;
    }
}
```

### Paso 3: Llamar en `OnStartup`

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
            await InitializeSystemClockMonitorAsync();  // ← NUEVA LÍNEA
        }).GetAwaiter().GetResult();

        Dispatcher.Invoke(() => ShowSplashScreen());
    }
    catch (Exception ex)
    {
        // Error handling...
    }
}
```

## Flujo de Ejecución

```
┌─────────────────────────────────────┐
│  App.xaml.cs OnStartup              │
└──────────────┬──────────────────────┘
               │
               ├─→ ConfigureServices()
               │   └─→ AddInfrastructureServices()
               │       └─→ Register ISystemClockMonitor (singleton)
               │
               ├─→ InitializeComplianceAndLicenseAsync()
               │   └─→ ILicenseService.ValidateCurrentMachineAsync()
               │
               ├─→ InitializeDatabaseAsync()
               │
               └─→ InitializeSystemClockMonitorAsync() ✓ NEW
                   └─→ Monitor.InitializeAsync()
                       ├─→ EvaluateLicenseStateAsync()
                       │   ├─→ Detecta manipulación de reloj
                       │   ├─→ Evalúa expiración
                       │   ├─→ Aplica reglas (grace/lockdown)
                       │   └─→ Dispara eventos
                       │
                       └─→ MonitoringLoopAsync() [Background]
                           └─→ Ejecuta cada 60 segundos
```

## Casos de Uso

### 1. Licencia Activa → Expiración
```
Hora: 2026-06-07 14:00
Estado: Active
Razón: "License valid until 2026-06-08"

[después de 24 horas]

Hora: 2026-06-08 14:01
Evento: ExpiryStateChanged (Active → InGrace)
Estado: InGrace
Razón: "In grace period. Remaining: 29 days, 23 hours"
Efecto: Sistema opera en read-only
```

### 2. Manipulación de Reloj Detectada
```
LastTrustedRun: 2026-06-07 14:30
CurrentTime: 2026-06-05 10:00 ← Retrasado 2+ días

Evento: ClockTamperingDetected
Razón: "Clock tampering detected!"
Efecto: Lockdown inmediato
Estado: license.IsClockTampered = true
Resultado: Acceso denegado, redirige a "Licencia Expirada"
```

### 3. Período de Gracia Vencido
```
ExpiryDate: 2026-06-08
GraceEndDate: 2026-07-08 (30 días después)
CurrentTime: 2026-07-09 14:00

Evento: ExpiryStateChanged (InGrace → Expired)
Efecto: Lockdown absoluto
UI: Pantalla "Licencia Expirada" con opción de renovación
```

## Validación de Arquitectura

✅ **Singleton Pattern:** Uno por aplicación
✅ **Thread-Safe:** CancellationTokenSource + async/await
✅ **Events:** Permite a UI y servicios reaccionar
✅ **Encrypted Storage:** DPAPI para protección de reloj
✅ **PostgreSQL-Only:** No depende de SQLite
✅ **DI Integration:** Inyectable y observable
✅ **Clean Architecture:** Interfaces separadas por capa (Core/Infrastructure)

## Próximos Pasos

1. **UI Integration:** Crear vista `LicenseExpiredWindow.xaml` que se muestre en lockdown
2. **Periodic Persistence:** Guardar `LastTrustedRunUtc` cada hora durante ejecución normal
3. **Event Subscriptions:** Que servicios se suscriban a eventos de expiración
4. **Telemetría:** Log eventos de manipulación de reloj para auditoria

