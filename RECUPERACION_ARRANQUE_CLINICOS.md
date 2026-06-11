# RECUPERACIÓN DE ARRANQUE — ClinicOS

**Fecha:** 2026-06-11
**Objetivo de éxito:** ClinicOS abre la interfaz principal sin errores fatales.
**Estado:** ❌ NO abre la interfaz. Bloqueador fatal identificado y confirmado por ejecución real.
**Modo de operación:** Diagnóstico forense. **NO se aplicó ninguna corrección** (instrucción explícita: *NO corregir automáticamente. Detenerse*).

---

## RESUMEN EJECUTIVO

El arranque **no llega a mostrar ninguna ventana**. La aplicación ejecuta toda la
inicialización de fondo (licencia, base de datos, reloj del sistema) y, al intentar
mostrar la primera ventana (`SplashWindow`), lanza una excepción **fatal de
Inyección de Dependencias**: se intenta resolver un servicio **Scoped** desde el
**Root Provider** con `ValidateScopes = true`.

> **El bloqueador NO es PostgreSQL.** Los fallos de PostgreSQL, HWID e integridad se
> capturan y degradan (warnings); el proceso continúa. El **único error fatal** que
> impide abrir la interfaz es el de scope de DI al construir `SplashWindow`.

---

## 1. CAUSA RAÍZ CONFIRMADA

**Violación de tiempo de vida (lifetime/scope) de Inyección de Dependencias.**

`App.ShowSplashScreen()` resuelve `SplashWindow` **directamente desde el Root
Provider** (`App.ServiceProvider`). `SplashWindow` depende de
`ISecondaryNodeAuthenticationService` (**Scoped**), que a su vez depende de
`IEquipmentAuthorizationService` (**Scoped**). El contenedor se construyó con
`ValidateScopes = true`, por lo que resolver un servicio Scoped desde el Root
Provider —sin crear un `IServiceScope`— **lanza una excepción fatal**.

### Cadena de dependencias que rompe el arranque

```
App.ServiceProvider (Root, Singleton)   [ValidateScopes = true]
   └─ GetRequiredService<SplashWindow>()           ← App.xaml.cs:399 (ShowSplashScreen)
        └─ SplashWindow  (Transient)               ← App.xaml.cs:202
             └─ ISecondaryNodeAuthenticationService (Scoped)   ← InfrastructureServiceExtensions.cs:205
                  └─ IEquipmentAuthorizationService (Scoped)   ← InfrastructureServiceExtensions.cs:203
                       ✖ "Cannot resolve scoped service from root provider"
```

### Mensaje de error exacto (literal del log)

```
System.InvalidOperationException: Cannot resolve
'OS.Core.Application.Interfaces.ISecondaryNodeAuthenticationService' from root
provider because it requires scoped service
'OS.Core.Application.Interfaces.IEquipmentAuthorizationService'.
```

### Archivo responsable
`src/Presentation/App.xaml.cs`

### Método responsable
`App.ShowSplashScreen()` — resuelve `SplashWindow` desde el Root Provider:

```csharp
// src/Presentation/App.xaml.cs : 397-401
private void ShowSplashScreen()
{
    var splash = ServiceProvider.GetRequiredService<SplashWindow>();  // ← Root Provider, sin scope
    splash.Show();
}
```

Disparado desde `OnStartup` (`Dispatcher.Invoke(() => ShowSplashScreen());`, línea 75-78).

### Factores contribuyentes (mismo defecto, misma raíz)
- `App.xaml.cs:202` — `SplashWindow` registrado como `Transient` y resuelto sin scope.
- `App.xaml.cs:205` — `BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true })`
  (correcto que esté activo: expone el defecto en lugar de ocultarlo).
- `App.xaml.cs:179-180` — registro **duplicado** de `IEquipmentAuthorizationService` /
  `ISecondaryNodeAuthenticationService` como `Scoped` (ya registrados en
  `InfrastructureServiceExtensions.cs:203-205`). No es la causa, pero confirma la
  intención de que estos servicios sean Scoped.
- `src/Presentation/UI/Views/SplashWindow.xaml.cs:23-28` — el constructor inyecta
  `ISecondaryNodeAuthenticationService` (Scoped) en una ventana resuelta desde el Root.

### CLASIFICACIÓN
**Defecto de código C# de ClinicOS — Violación de scope/lifetime de Inyección de
Dependencias (resolución de servicio Scoped desde Root Provider).**
No es un fallo de PostgreSQL, ni de binarios externos, ni de configuración del entorno.

---

> ## ACTUALIZACIÓN 2026-06-11 (2ª sesión — corrección autorizada y aplicada)
> El usuario autorizó **exclusivamente** corregir el fatal de DI en
> `App.ShowSplashScreen()`. Se aplicó, se compiló (Release, 0 errores), se ejecutaron
> los tests (216 OK), y se ejecutó la app real. **El fatal de DI quedó eliminado**, pero
> **apareció un NUEVO bloqueador** (cuelgue por dependencia circular de DI). El detalle
> del nuevo bloqueador está en la sección **§7 — NUEVO BLOQUEADOR** al final de este
> documento. Conforme a la instrucción *"Si aparece un nuevo error: DETENERSE"*, no se
> corrigió el nuevo bloqueador. Las secciones §2-§5 originales se conservan como estaban
> y se complementan en §7.

## 2. CORRECCIÓN APLICADA

**(1ª sesión: NINGUNA. 2ª sesión: aplicada la corrección autorizada — ver §7.)**

Conforme a la instrucción explícita *"NO corregir automáticamente. Detenerse"*, el
trabajo se detuvo tras confirmar la causa raíz. A continuación se documenta la
**corrección propuesta** (pendiente de autorización), **no ejecutada**:

> Crear un `IServiceScope` antes de resolver `SplashWindow` y mantenerlo vivo durante
> el ciclo de vida de la ventana, o bien promover la cadena de servicios a un lifetime
> compatible con el Root. Ejemplo de la primera opción:
>
> ```csharp
> private void ShowSplashScreen()
> {
>     var scope = ServiceProvider.CreateScope();
>     var splash = scope.ServiceProvider.GetRequiredService<SplashWindow>();
>     splash.Closed += (_, _) => scope.Dispose();   // liberar el scope al cerrar
>     splash.Show();
> }
> ```
>
> Decisión arquitectónica a validar con el responsable antes de tocar código, porque
> afecta el lifetime de los servicios `Scoped` de autenticación de nodo/equipo.

---

## 3. EVIDENCIA ANTES

### Evidencia A — Stack trace fatal completo (ejecución real, binarios `E:\Clinic_OS\src`)
Archivo: `%LOCALAPPDATA%\SoftwareOS\logs\app20260610.log` — 2026-06-10 16:56:11.322

```
[FTL] Error fatal en el bloque de configuración de servicios e infraestructura.
System.InvalidOperationException: Cannot resolve
'OS.Core.Application.Interfaces.ISecondaryNodeAuthenticationService' from root
provider because it requires scoped service
'OS.Core.Application.Interfaces.IEquipmentAuthorizationService'.
   at Microsoft.Extensions.DependencyInjection.ServiceLookup.CallSiteValidator.ValidateResolution(...)
   at Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService[T](IServiceProvider provider)
   at OS.Presentation.UI.Views.SplashWindow..ctor() in ...\SplashWindow.xaml.cs:line 33
   at OS.Presentation.App.ShowSplashScreen() in ...\App.xaml.cs:line 397
   at OS.Presentation.App.<OnStartup>b__8_2() in ...\App.xaml.cs:line 77
   at System.Windows.Threading.Dispatcher.Invoke(Action callback)
   at OS.Presentation.App.OnStartup(StartupEventArgs e) in ...\App.xaml.cs:line 75
```

### Verificación del código fuente CANON (idéntico al ejecutado)
- `src/Infrastructure/Services/SecondaryNodeAuthenticationService.cs:22-29` — el
  constructor exige `IEquipmentAuthorizationService` (Scoped).
- `src/Infrastructure/InfrastructureServiceExtensions.cs:203` → `AddScoped<IEquipmentAuthorizationService, ...>`
- `src/Infrastructure/InfrastructureServiceExtensions.cs:205` → `AddScoped<ISecondaryNodeAuthenticationService, ...>`
- `src/Presentation/App.xaml.cs:205` → `BuildServiceProvider(... ValidateScopes = true)`
- `src/Presentation/App.xaml.cs:399` → `ServiceProvider.GetRequiredService<SplashWindow>()`

---

## 4. EVIDENCIA DESPUÉS

**N/A — no se aplicó corrección.** No existe "estado después" porque, por instrucción,
el proceso se detuvo tras el diagnóstico.

---

## 5. RESULTADO DE EJECUCIÓN REAL

### Ejecución fresca del binario CANON (2026-06-11 02:41)
Comando:
```
set CLINICOS_LICENSE_MODE=DEVELOPER
E:\Clinic_OS\Clinic_OS_CANON\src\Presentation\bin\Release\net8.0-windows\OS.Presentation.exe
```
Resultado: **EXIT CODE 124** (timeout 30 s) — el proceso quedó **colgado en el
`MessageBox` modal "Fallo Crítico de Dependencias"**. **No se abrió ninguna ventana
de interfaz.** La línea `Log.Fatal` no se vació al log porque se escribe *después* del
`MessageBox.Show` (App.xaml.cs:85-91) y el proceso fue terminado antes de cerrar el diálogo.

Log generado: `%LOCALAPPDATA%\SoftwareOS\logs\app20260611.log` — última línea registrada:

```
2026-06-11 02:41:50.699 [INF] DEVELOPER mode detected - skipping license validation
2026-06-11 02:41:51.007 [WRN] No se pudo inicializar la protección del directorio local de PostgreSQL.
        System.InvalidOperationException: El directorio de datos está protegido con un HWID diferente.   ← NO FATAL (degrada)
2026-06-11 02:41:51.047 [WRN] La verificación de integridad no pudo completarse...
        Cannot consume scoped service 'IAuditService' from singleton 'IIntegrityCheckService'.            ← NO FATAL (degrada)
2026-06-11 02:41:51.054 [INF] postgres.exe exists: false
2026-06-11 02:41:51.055 [ERR] PostgreSQL portable no inició durante la inicialización de base de datos.
        System.IO.FileNotFoundException: postgres.exe not found ...\Database\bin\postgres.exe              ← NO FATAL (degrada)
2026-06-11 02:41:51.074 [INF] SystemClockMonitor initialized successfully. Lifecycle monitoring active.
   <<< fin del log; el proceso se cuelga aquí en el MessageBox modal del fatal de DI; sin UI >>>
```

**Interpretación:** el arranque progresa por toda la inicialización de fondo (los tres
fallos anteriores son capturados y degradados), llega a `ShowSplashScreen()` y muere en
el fatal de scope de DI — exactamente el mismo punto que la Evidencia A, que sí logró
volcar el stack completo.

**Criterio de éxito:** ❌ NO cumplido. ClinicOS **no** abre la interfaz principal.

---

## 6. SIGUIENTE BLOQUEADOR (probable, tras corregir el fatal de DI)

Una vez resuelto el fatal de DI, el siguiente obstáculo confirmado por el log es
**PostgreSQL no arranca** (hoy degradado a solo-lectura, pero bloqueante para la
operación real):

| # | Síntoma (log real) | Archivo / método | Naturaleza |
|---|--------------------|------------------|------------|
| B1 | `postgres.exe exists: false` → `FileNotFoundException` (árbol CANON) | `PostgresProcessManager.ValidatePaths()` — `PostgresProcessManager.cs:170`; ruta construida en `InfrastructureServiceExtensions.cs:89-97` | Binarios PostgreSQL **no copiados** a `bin\...\Database\bin` del árbol CANON |
| B1' | `PostgreSQL process exited before the server became ready` (árbol `E:\Clinic_OS\src`, 3 reintentos) | `PostgresProcessManager.WaitForServerReadyAsync()` — `PostgresProcessManager.cs:447` | Cuando el binario **sí** existe, el clúster generado por `initdb` no arranca (hipótesis previa: `timezone_abbreviations`, pendiente de confirmar con stderr de postgres) |
| B2 | `El directorio de datos está protegido con un HWID diferente` | `DataDirectoryProtectionService.InitializeProtectedDataDirectoryAsync()` — `DataDirectoryProtectionService.cs:102` | Directorio `pg_data` protegido con HWID de otra máquina |
| B3 | `Cannot consume scoped service 'IAuditService' from singleton 'IIntegrityCheckService'` | `InfrastructureServiceExtensions.InitializeDatabaseAsync()` — `:233`; registro de `IIntegrityCheckService` como Singleton | Segunda violación de scope de DI (Singleton ← Scoped), hoy degradada |

> Estos cuatro son **no-fatales hoy** (se capturan y el arranque continúa), pero impiden
> persistencia/funcionalidad real y deben tratarse después del fatal de DI. **No se
> investigaron en profundidad** porque la instrucción es detenerse en el primer bloqueador.

---

---

# §7. NUEVO BLOQUEADOR (2ª sesión — tras corregir el fatal de DI)

## 7.0 Corrección aplicada (autorizada)

**Único archivo modificado:** `src/Presentation/App.xaml.cs`, método `ShowSplashScreen()`.

```csharp
// ANTES
private void ShowSplashScreen()
{
    var splash = ServiceProvider.GetRequiredService<SplashWindow>();
    splash.Show();
}

// DESPUÉS
private void ShowSplashScreen()
{
    // SplashWindow depende de servicios Scoped (ISecondaryNodeAuthenticationService →
    // IEquipmentAuthorizationService). Con ValidateScopes=true no pueden resolverse desde
    // el Root Provider, por lo que se crea un scope dedicado cuya vida se ata a la ventana.
    var scope = ServiceProvider.CreateScope();
    var splash = scope.ServiceProvider.GetRequiredService<SplashWindow>();
    splash.Closed += (_, _) => scope.Dispose();
    splash.Show();
}
```

Cumple las restricciones: no toca PostgreSQL/licencias/HWID/integridad, no cambia
lifetimes, no introduce Service Locator adicional (usa el `IServiceScope` estándar de DI).

## 7.1 Resultados del procedimiento autorizado

| Paso | Resultado |
|------|-----------|
| 1. Corrección mínima | ✅ Aplicada (solo `ShowSplashScreen()`) |
| 2. Build Release | ✅ **0 errores**, 40 warnings preexistentes (ninguno del cambio) |
| 3. Tests | ✅ **216 superados, 0 con error** (`OS.Tests.dll`, 1m16s) |
| 4. Ejecución real | ❌ **La interfaz NO abre** — el proceso queda colgado, sin crash |
| 5. stdout | Vacío (`/tmp/clinicos_run*_stdout.txt`) — WPF no escribe a stdout |
| 6. stderr | Vacío (`/tmp/clinicos_run*_stderr.txt`) |
| 7. logs | `app20260611.log` se congela tras `SystemClockMonitor` (sin nueva línea) |

**El fatal de DI original (`Cannot resolve ... from root provider`) DESAPARECIÓ del log.**
La corrección autorizada funcionó para el bloqueador objetivo. Pero el arranque ahora
revela un bloqueador distinto, antes inalcanzable porque el contenedor abortaba primero.

### Evidencia de que la UI no abre (ejecución real)
- Enumeración de ventanas top-level del proceso (PowerShell `EnumWindows`) en t+2/4/6/9s:
  el `HwndWrapper` de WPF existe pero **`vis=False`** en todos los muestreos → `Show()`
  nunca se completa.
- Captura de pantalla a t+9s (`_splash_capture.png`): **no aparece ninguna ventana de
  ClinicOS**; solo el escritorio/terminal.
- El proceso no termina (exit 124 por timeout en las corridas acotadas).

## 7.2 ERROR EXACTO

**Tipo:** Cuelgue (deadlock/recursión infinita de resolución) — **dependencia circular
en el grafo de Inyección de Dependencias**, NO una excepción.

El hilo de UI queda atrapado resolviendo `ClinicDbContext`, cuyo grafo de dependencias
se referencia a sí mismo. El `StackGuard` de `Microsoft.Extensions.DependencyInjection`
desvía la recursión a hilos del pool (`RunOnEmptyStack`) en lugar de lanzar
`StackOverflowException`, por lo que **no hay excepción ni log**: el proceso simplemente
cuelga con la ventana invisible.

Por qué no se veía antes: con el bug original, `BuildServiceProvider(ValidateScopes=true)`
fallaba al resolver `SplashWindow` desde el Root **antes** de tocar este grafo. Al
resolver ahora dentro de un scope válido, EF Core construye `DbContextOptions<ClinicDbContext>`
y entra en el ciclo.

## 7.3 CICLO EXACTO (archivo → método → línea)

```
ClinicDbContext  (Scoped)
  └─ requiere DbContextOptions<ClinicDbContext>
       └─ factory de opciones:
          src/Infrastructure/Data/Configuration/MultiDbContextConfiguration.cs
          → AddMultiDbContexts(), AddDbContext<ClinicDbContext>((sp,options)=>{...})  líneas 63-79
            └─ sp.GetService<LicenseValidationInterceptor>()                          línea 69
                 └─ LicenseValidationInterceptor (Scoped)
                    src/Infrastructure/Data/LicenseValidationInterceptor.cs
                    → ctor(IDeploymentModeService, ApplicationAudit auditService, ILogger)  líneas 21-24
                      └─ ApplicationAudit = OS.Application.Interfaces.IAuditService
                           └─ IAuditService → AuditService                            (registro: InfrastructureServiceExtensions.cs:67)
                              src/Infrastructure/Security/AuditService.cs
                              → ctor(IUnitOfWork unitOfWork)                           línea 16
                                └─ IUnitOfWork → UnitOfWork                            (registro: InfrastructureServiceExtensions.cs:65)
                                   src/Infrastructure/Data/UnitOfWork.cs
                                   → ctor(IApplicationDbContext dbContext)             línea 23
                                     └─ IApplicationDbContext → ClinicDbContext        (registro: InfrastructureServiceExtensions.cs:63)
                                        ✖ VUELVE A ClinicDbContext  → CICLO INFINITO
```

**Resumen del lazo:**
`ClinicDbContext` → `DbContextOptions` → `LicenseValidationInterceptor` → `IAuditService`
(`AuditService`) → `IUnitOfWork` (`UnitOfWork`) → `IApplicationDbContext` → **`ClinicDbContext`**.

## 7.4 ARCHIVO EXACTO / MÉTODO EXACTO

- **Punto donde se cierra el ciclo (registro):** `src/Infrastructure/InfrastructureServiceExtensions.cs:63`
  → `services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ClinicDbContext>());`
- **Punto que introduce la arista hacia el interceptor:** `src/Infrastructure/Data/Configuration/MultiDbContextConfiguration.cs:69`
  → `var interceptor = serviceProvider.GetService<LicenseValidationInterceptor>();` dentro de
  `AddMultiDbContexts` / `AddDbContext<ClinicDbContext>` (líneas 63-79).
- **Eslabón intermedio:** `src/Infrastructure/Data/LicenseValidationInterceptor.cs:21-24`
  (ctor exige `IAuditService`).
- **Eslabón intermedio:** `src/Infrastructure/Security/AuditService.cs:16` (ctor exige `IUnitOfWork`).
- **Eslabón que retorna al DbContext:** `src/Infrastructure/Data/UnitOfWork.cs:23` (ctor exige `IApplicationDbContext`).

## 7.5 STACK TRACE EXACTO (capturado con dotnet-stack del proceso colgado, PID 9004)

Hilo de UI (0x25F0), patrón que se repite cíclicamente (fragmento representativo):

```
System.Threading.SynchronizationContext.WaitHelper(...)
System.Threading.WaitHandle.WaitOneNoCheck(...)
Microsoft.Extensions.DependencyInjection.ServiceLookup.StackGuard.RunOnEmptyStackCore(...)
Microsoft.Extensions.DependencyInjection.ServiceLookup.StackGuard.RunOnEmptyStack(...)
Microsoft.Extensions.DependencyInjection.ServiceLookup.CallSiteRuntimeResolver.Resolve(...)
...
OS.Infrastructure.Data.Configuration.MultiDbContextConfiguration+<>c__DisplayClass0_0.<AddMultiDbContexts>b__1(IServiceProvider, DbContextOptionsBuilder)
Microsoft.EntityFrameworkCore...EntityFrameworkServiceCollectionExtensions.CreateDbContextOptions(...)
...
OS.Infrastructure.InfrastructureServiceExtensions+<>c.<AddInfrastructureServices>b__0_1(IServiceProvider)
Microsoft.Extensions.DependencyInjection...VisitConstructor(...)
...
OS.Infrastructure.Data.Configuration.MultiDbContextConfiguration+<>c__DisplayClass0_0.<AddMultiDbContexts>b__1(IServiceProvider, DbContextOptionsBuilder)   ← se repite
...
OS.Infrastructure.InfrastructureServiceExtensions+<>c.<AddInfrastructureServices>b__0_1(IServiceProvider)   ← se repite
```

- `<AddInfrastructureServices>b__0_1` = la lambda de `InfrastructureServiceExtensions.cs:63`
  (`IApplicationDbContext` → `GetRequiredService<ClinicDbContext>()`).
- `<AddMultiDbContexts>b__1` = la lambda de opciones de `ClinicDbContext` en
  `MultiDbContextConfiguration.cs:63-79` (que resuelve el interceptor en :69).

La alternancia repetida de estos dos frames a lo largo de toda la pila **es** la
dependencia circular materializada en runtime. Stack completo en:
`...\tool-results\b90cycczm.txt` (este equipo).

## 7.6 CLASIFICACIÓN

**Defecto de código C# de ClinicOS — Dependencia circular en el grafo de Inyección de
Dependencias** (`ClinicDbContext` ⇄ interceptor ⇄ audit ⇄ unit-of-work ⇄ DbContext).
Se manifiesta como cuelgue silencioso del arranque (sin excepción ni log). No es
PostgreSQL, ni licencias, ni HWID, ni integridad.

> Nota: este ciclo es **independiente** de los bloqueadores no-fatales B1/B2/B3 listados
> en §6 (postgres.exe ausente, HWID, integridad). Aquellos siguen degradándose sin
> abortar; este nuevo bloqueador cuelga el hilo de UI **antes** de que el splash pueda
> mostrarse.

---

## DETENCIÓN (2ª sesión)

Corrección autorizada aplicada y verificada (build + tests OK). Apareció un **nuevo
bloqueador** (dependencia circular de DI). **Conforme a la instrucción, me detengo y NO
lo corrijo automáticamente.** El siguiente bloqueador después del fatal de DI queda
documentado arriba (§7) con error, archivo, método y stack trace exactos. A la espera de
autorización para abordarlo.
