# BUILD_CANON.md

**Fecha**: 2026-06-10
**Repositorio**: E:\Clinic_OS\Clinic_OS_CANON
**Comando**: dotnet build Nuevo_Sistema.sln -c Release
**Objetivo**: Validar compilación Release

---

## EJECUCIÓN

```
dotnet build Nuevo_Sistema.sln -c Release
```

---

## RESULTADO DE BUILD

### Estado General
✓ **EXITOSO** - Exit code: 0
✓ **Compilación correcta**
⚠ **Con warnings** (no críticos)
✓ **Todos los proyectos compilados**

---

## PROYECTOS COMPILADOS

| Proyecto | Ruta de Salida | Estado |
|----------|----------------|--------|
| OS.Domain | src/Core/Domain/bin/Release/net8.0/OS.Domain.dll | ✓ Compilado |
| OS.Application | src/Core/Application/bin/Release/net8.0/OS.Application.dll | ✓ Compilado |
| OS.Infrastructure | src/Infrastructure/bin/Release/net8.0/OS.Infrastructure.dll | ✓ Compilado |
| OS.Presentation | src/Presentation/bin/Release/net8.0-windows/OS.Presentation.dll | ✓ Compilado |
| OS.Tests | src/Core/OS.Tests/bin/Release/net8.0-windows/OS.Tests.dll | ✓ Compilado |

---

## ERRORES

**NINGUNO**
- El comando completó con exit code 0
- No se reportaron errores de compilación
- No se detectaron referencias rotas
- No se detectaron dependencias faltantes

---

## WARNINGS

### Resumen
- **Total warnings**: ~40+
- **Tipo predominante**: CS0618 (APIs obsoletas)
- ** Severidad**: No críticos (son deprecaciones planeadas)

### Categorización de Warnings

#### 1. CS0618 - APIs Obsoletas de IDeploymentModeService (~35 warnings)

**Propósito**: Migración al modelo canónico de licencias

**APIs obsoletas utilizadas**:
- `IDeploymentModeService.Capabilities` → "Use the new canonical model properties instead"
- `IDeploymentModeService.CurrentMode` → "Use CurrentLicenseMode, CurrentDeploymentType, and CurrentUserRole instead"
- `IDeploymentModeService.IsDemo` → "Use CurrentLicenseMode == LicenseMode.Demo instead"
- `IDeploymentModeService.IsLan` → "Use CurrentDeploymentType == DeploymentType.Lan instead"
- `IDeploymentModeService.IsStandalone` → "Use CurrentDeploymentType == DeploymentType.Standalone instead"

**Archivos afectados**:
- Infrastructure/Configuration/NavigationEditionGate.cs
- Infrastructure/Configuration/EditionAccessService.cs
- Infrastructure/InfrastructureServiceExtensions.cs
- Infrastructure/Configuration/DeploymentConnectionStringProvider.cs
- Infrastructure/Data/LicenseValidationInterceptor.cs
- Infrastructure/Data/DemoDataSeeder.cs
- Infrastructure/Services/SecondaryNodeAuthenticationService.cs
- Infrastructure/Security/ReadOnlyModeService.cs
- Infrastructure/Configuration/DeploymentModeService.cs
- Presentation/App.xaml.cs
- Presentation/Localization/LocaleManager.cs
- Presentation/UI/Behaviors/DemoModeBehavior.cs
- Presentation/UI/Views/SplashWindow.xaml.cs
- Tests/DemoModeTests.cs
- Tests/LicenseSecurityPhase7Tests.cs

**Observación**: Estos warnings son INTENCIONALES y documentan la migración en progreso al modelo canónico definido en CLINICOS_BUSINESS_CANON.md y CLINICOS_LICENSE_CONTRACT.md

#### 2. CS0649 - Campo No Asignado (1 warning)

**Archivo**: Infrastructure/Configuration/DeploymentModeService.cs:17
**Mensaje**: El campo 'DeploymentModeService._licenseModeOverrideCanonical' nunca se asigna y siempre tendrá el valor predeterminado
**Severidad**: No crítico - probablemente campo preparado para uso futuro

#### 3. CS8604 - Posible Referencia Nula (1 warning)

**Archivo**: Presentation/Localization/LocaleManager.cs:234
**Mensaje**: Posible argumento de referencia nula para el parámetro "fileName" en "void LocaleManager.ReloadLanguageFile(string fileName)"
**Severidad**: No crítico - warning de nullable reference types

---

## REFERENCIAS ROTAS

**NINGUNA**
- Todas las referencias entre proyectos se resolvieron correctamente
- OS.Domain → Sin dependencias externas
- OS.Application → Referencia a OS.Domain ✓
- OS.Infrastructure → Referencias a OS.Domain y OS.Application ✓
- OS.Presentation → Referencias a OS.Domain, OS.Application, OS.Infrastructure ✓
- OS.Tests → Referencia a OS.Infrastructure ✓

---

## DEPENDENCIAS FALTANTES

**NINGUNA**
- Todas las dependencias NuGet fueron restauradas exitosamente
- No se detectaron dependencias faltantes en tiempo de compilación
- No se detectaron dependencias de proyectos externos

---

## REFERENCIAS ABSOLUTAS

### Referencias a Archivos Externos Condicionales

#### 1. Certificado Público V2
**Archivo**: OS.Presentation.csproj línea 95
**Referencia**: ..\..\installer-assets\public-certificates\ClinicOS_LicenseSigning_V2.cer
**Condición**: Condition="Exists('..\..\installer-assets\public-certificates\ClinicOS_LicenseSigning_V2.cer')"
**Estado**: REFERENCIA OPCIONAL - No bloquea compilación
**Impacto**: Build exitoso sin este archivo

#### 2. Hash de Binarios PostgreSQL
**Archivo**: OS.Presentation.csproj línea 97
**Referencia**: ..\Infrastructure\Database\pg_bin\binaries.sha256
**Condición**: Condition="Exists('..\Infrastructure\Database\pg_bin\binaries.sha256')"
**Estado**: REFERENCIA OPCIONAL - No bloquea compilación
**Impacto**: Build exitoso sin este archivo

---

## TARGETS DE VALIDACIÓN

### ValidatePostgresPortableForPublish (OS.Infrastructure.csproj)
**Líneas**: 45-49
**Condición**: BeforeTargets="Publish"
**Validaciones**:
- Database\pg_bin\postgres.exe debe existir
- Database\pg_bin\pg_isready.exe debe existir
- Database\pg_data\PG_VERSION debe existir

**Estado**: NO EJECUTADO - Este target solo se ejecuta durante `dotnet publish`, no durante `dotnet build`
**Impacto en build**: Ninguno - Build Release exitoso sin validar PostgreSQL

### ValidatePostgresPortableForDistributablePublish (OS.Presentation.csproj)
**Líneas**: 100-104
**Condición**: BeforeTargets="Publish" AND Configuration != Debug AND Configuration != Release
**Validaciones**:
- ..\Infrastructure\Database\pg_bin\postgres.exe debe existir
- ..\Infrastructure\Database\pg_bin\pg_isready.exe debe existir
- ..\Infrastructure\Database\pg_data\PG_VERSION debe existir

**Estado**: NO EJECUTADO - Configuration es "Release", por lo tanto la condición es falsa
**Impacto en build**: Ninguno - Build Release exitoso sin validar PostgreSQL

---

## OUTPUTS GENERADOS

### DLLs Principales
- OS.Domain.dll
- OS.Application.dll
- OS.Infrastructure.dll
- OS.Presentation.dll
- OS.Tests.dll

### Archivos de Configuración Copiados
- appsettings.json (CopyToOutputDirectory="PreserveNewest")
- assets/**/* (recursos copiados)
- migration-profiles/*.json (recursos de migración)

---

## OBSERVACIONES CRÍTICAS

### 1. Migración a Modelo Canónico Incompleta
**Evidencia**: 35+ warnings CS0618 sobre APIs obsoletas de IDeploymentModeService
**Estado**: El código aún utiliza APIs antiguas mientras se migra al nuevo modelo canónico
**Impacto**: Funcional pero requiere limpieza técnica
**Referencia**: CLINICOS_BUSINESS_CANON.md y CLINICOS_LICENSE_CONTRACT.md definen el modelo destino

### 2. PostgreSQL Portable NO Validado en Build
**Evidencia**: Targets de validación solo se ejecutan en `dotnet publish`
**Estado**: Build Release exitoso sin verificar existencia de binarios PostgreSQL
**Impacto**: No se puede confirmar que PostgreSQL portable está presente
**Riesgo**: Publicación fallará si PostgreSQL portable no existe

### 3. Archivos Externos Opcionales
**Evidencia**: Referencias condicionales a certificados y hashes
**Estado**: Build exitoso sin estos archivos
**Impacto**: Estos archivos son requeridos para runtime pero no para compilación

---

## CONCLUSIÓN FASE 3

### Compilación
✓ **EXITOSA** - Todos los proyectos compilaron
✓ **Sin errores** - No se detectaron errores críticos
⚠ **Con warnings** - 40+ warnings de deprecación planeada

### Referencias
✓ **Todas resueltas** - No hay referencias rotas
✓ **Dependencias completas** - No faltan dependencias

### Riesgos Detectados
⚠ Migración a modelo canónico incompleta (35+ warnings)
⚠ PostgreSQL portable no validado en build
⚠ Archivos externos opcionales no verificados

### Estado de Reconstrucción
✓ El código fuente puede compilarse completamente
⚠ La validación de recursos externos (PostgreSQL, certificados) requiere `dotnet publish`
⚠ La ejecución runtime requiere recursos externos no validados en build

### Próxima Acción
Inventario de dependencias reales requeridas para runtime

---

**FIN DE FASE 3**
