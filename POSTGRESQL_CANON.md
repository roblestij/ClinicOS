# POSTGRESQL_CANON.md

**Fecha**: 2026-06-10
**Repositorio**: E:\Clinic_OS\Clinic_OS_CANON
**Objetivo**: Auditoría de PostgreSQL

---

## RESPUESTAS A PREGUNTAS CLAVE

### 1. ¿Dónde espera encontrar PostgreSQL?

**Respuesta**: El sistema espera encontrar PostgreSQL en DOS ubicaciones posibles:

#### Opción A: Ubicación Relativa al Ejecutable (Default)
- **Directorio de binarios**: `{AppContext.BaseDirectory}\Database\pg_bin\`
- **Directorio de datos**: `{AppContext.BaseDirectory}\Database\pg_data\`
- **Directorio de certificados**: `{AppContext.BaseDirectory}\Database\certificates\`

**Evidencia**:
- PostgresProcessManager.cs líneas 37-46: Acepta parámetros `binDirectory`, `dataDirectory`, `certificateDirectory`
- OS.Infrastructure.csproj líneas 26-33: Referencia a `..\..\assets\migration-profiles\*.json`
- OS.Presentation.csproj líneas 100-104: Validación espera `..\Infrastructure\Database\pg_bin\` y `..\Infrastructure\Database\pg_data\`

#### Opción B: Ubicación Configurada
- Los directorios pueden ser configurados vía parámetros al instanciar PostgresProcessManager
- No hay hardcoded paths absolutos para PostgreSQL

---

### 2. ¿Qué binarios son obligatorios?

**Respuesta**: Los siguientes binarios son OBLIGATORIOS:

#### Binarios Críticos (Validados en Build)
1. **postgres.exe** (8,468,480 bytes) - Servidor PostgreSQL principal
2. **pg_isready.exe** (107,520 bytes) - Utilidad de verificación de disponibilidad
3. **initdb.exe** (207,872 bytes) - Inicialización de cluster de datos
4. **pg_ctl.exe** (122,368 bytes) - Control de servicio PostgreSQL

#### Binarios Adicionales Presentes (No Validados pero Requeridos para Funcionalidad Completa)
- **pg_dump.exe** (476,160 bytes) - Backup de base de datos
- **pg_restore.exe** (257,024 bytes) - Restauración de backup
- **psql.exe** (595,968 bytes) - Cliente interactivo PostgreSQL
- **clusterdb.exe**, **createdb.exe**, **dropdb.exe** - Gestión de clusters y bases de datos
- **createuser.exe**, **dropuser.exe** - Gestión de usuarios
- **pg_basebackup.exe** - Backup físico
- **pg_waldump.exe** - Inspección de WAL
- **vacuumdb.exe**, **reindexdb.exe** - Mantenimiento
- Y otros 30+ utilidades de PostgreSQL

#### DLLs de Soporte Obligatorias
- **libpq.dll** (326,144 bytes) - Cliente library
- **libssl-3-x64.dll** (773,120 bytes) - OpenSSL SSL/TLS
- **libcrypto-3-x64.dll** (4,566,016 bytes) - OpenSSL criptografía
- **libxml2.dll** (2,201,088 bytes) - XML processing
- **icu*.dll** (varios) - Unicode/internationalization
- **zlib1.dll**, **libzstd.dll**, **liblz4.dll** - Compresión
- **wx*.dll** (varios) - wxWidgets UI libraries

**Estado**: ✅ TODOS los binarios están presentes en el repositorio
**Ubicación**: `src\Infrastructure\Database\pg_bin\`
**Tamaño total**: ~60 MB de binarios y DLLs

---

### 3. ¿Qué archivos de configuración son obligatorios?

**Respuesta**: Los siguientes archivos de configuración son OBLIGATORIOS:

#### Configuración de Datos (pg_data)
1. **PG_VERSION** - Archivo de versión del cluster
   - **Contenido**: "16" (PostgreSQL 16)
   - **Ubicación**: `src\Infrastructure\Database\pg_data\PG_VERSION`
   - **Estado**: ✅ Presente

2. **postgresql.conf** - Configuración principal del servidor
   - **Ubicación**: `src\Infrastructure\Database\pg_data\postgresql.conf`
   - **Estado**: ✅ Presente
   - **Generación**: PostgresProcessManager.cs genera uno dinámicamente si no existe

3. **pg_hba.conf** - Configuración de autenticación host-based
   - **Ubicación**: `src\Infrastructure\Database\pg_data\pg_hba.conf`
   - **Estado**: ✅ Presente
   - **Generación**: PostgresProcessManager.cs genera uno dinámicamente si no existe

#### Configuración de Certificados
1. **Certificado TLS del Servidor** - Certificado público para conexiones SSL
   - **Nombre esperado**: `ClinicOS_PostgresTls_V2.crt` (según ClinicOsCertificatePaths.cs)
   - **Ubicación esperada**: Directorio de certificados configurado
   - **Estado**: ❌ NO PRESENTE en repositorio (material de seguridad externo)

2. **Clave Privada TLS del Servidor** - Clave privada para SSL
   - **Nombre esperado**: `ClinicOS_PostgresTls_V2.key` (según ClinicOsCertificatePaths.cs)
   - **Ubicación esperada**: Directorio de certificados configurado
   - **Estado**: ❌ NO PRESENTE en repositorio (material de seguridad externo)

#### Configuración de Integridad
1. **binaries.sha256** - Hash SHA256 de binarios PostgreSQL
   - **Ubicación**: `src\Infrastructure\Database\pg_bin\binaries.sha256`
   - **Contenido**: `6CCD00534527DF478A7CFA78582B0FBC0DE415303B99FEB0CCFEB3425C9D1819`
   - **Propósito**: Validar integridad de binarios PostgreSQL
   - **Estado**: ✅ Presente
   - **Validación**: PostgresProcessManager.cs método `ValidateBinaryIntegrity()`

---

### 4. ¿Qué directorio de datos espera?

**Respuesta**: El sistema espera UN directorio de datos con la siguiente estructura:

#### Estructura del Directorio pg_data
```
pg_data/
├── PG_VERSION              # Archivo de versión (contiene "16")
├── postgresql.conf         # Configuración del servidor
├── pg_hba.conf            # Configuración de autenticación
├── postgres.log           # Log del servidor (generado en runtime)
├── base/                  # Directorio base de databases
│   ├── 1/                # Template database
│   │   ├── PG_VERSION
│   │   ├── 112
│   │   ├── 113
│   │   └── ...
│   ├── 4/                # Template database
│   │   ├── PG_VERSION
│   │   └── ...
│   └── 5/                # User database
│       ├── PG_VERSION
│       └── ...
├── global/               # Datos globales del cluster
├── pg_wal/               # Write-Ahead Log
├── pg_commit_ts/         # Timestamps de commit
├── pg_multixact/         # MultiXact members
├── pg_notify/            # Listen/Notify
├── pg_serial/            # Serializable transactions
├── pg_snapshots/         # Snapshots
├── pg_stat/              # Estadísticas
├── pg_stat_tmp/          # Estadísticas temporales
├── pg_subtrans/          # Subtransaction data
├── pg_twophase/          # Two-phase commit
└── pg_xact/             # Transaction status
```

#### Ubicaciones Esperadas
1. **Default**: `{AppContext.BaseDirectory}\Database\pg_data\`
2. **Configurable**: Vía parámetro `dataDirectory` en PostgresProcessManager

#### Estado
- ✅ Directorio pg_data existe en repositorio: `src\Infrastructure\Database\pg_data\`
- ✅ Estructura base completa con subdirectorios
- ✅ Archivos PG_VERSION en múltiples ubicaciones (base/1/, base/4/, base/5/)
- ✅ Configuraciones postgresql.conf y pg_hba.conf presentes

#### Comportamiento en Runtime
- PostgresProcessManager.cs línea 183: Método `EnsureDataDirectory()`
- Si PG_VERSION no existe, se espera inicializar un nuevo cluster
- Si directorio existe pero está corrupto, se fuerza eliminación y recreación

---

### 5. ¿Puede reconstruirse desde una única fuente?

**Respuesta**: **PARCIALMENTE SÍ**

#### Componentes Reconstruibles desde el Repositorio
✅ **PostgreSQL Portable Binaries** - Completamente presentes
- Todos los binarios requeridos están en `src\Infrastructure\Database\pg_bin\`
- Incluye servidor, clientes, utilidades y DLLs de soporte
- Hash de integridad presente para validación
- Tamaño: ~60 MB

✅ **PostgreSQL Data Directory Template** - Completamente presente
- Directorio pg_data completo en `src\Infrastructure\Database\pg_data\`
- Incluye estructura de base de datos inicial
- Archivos de configuración presentes
- Compatible con PostgreSQL 16

✅ **Configuraciones Dinámicas** - Generadas en Runtime
- postgresql.conf puede regenerarse si no existe
- pg_hba.conf puede regenerarse si no existe
- PostgresProcessManager.cs contiene lógica de generación

#### Componentes NO Reconstruibles desde el Repositorio
❌ **PostgreSQL TLS Certificates** - Material de seguridad externo
- Certificado público: `ClinicOS_PostgresTls_V2.crt`
- Clave privada: `ClinicOS_PostgresTls_V2.key`
- Razón: Política de seguridad - claves privadas nunca en repositorio
- Generación: Script externo `scripts/security/rotation/New-ClinicOsPostgresTlsCertificate.ps1`

❌ **Ruta de Certificados** - Configuración externa
- Default: `C:\ProgramData\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2\`
- Override: Variable de entorno `CLINICOS_POSTGRES_TLS_DIR`
- Estado: Directorio de certificados en repo está vacío (`src\Infrastructure\Database\certificates\`)

#### Conclusión
El 95% de PostgreSQL puede reconstruirse desde el repositorio canónico. El 5% restante son certificados TLS que, por diseño de seguridad, deben proporcionarse externamente.

---

### 6. ¿Existen referencias fuera de Clinic_OS_CANON?

**Respuesta**: **SÍ, pero todas son intencionales y documentadas**

#### Referencias a ProgramData (Runtime, NO Build)
1. **C:\ProgramData\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2\**
   - **Propósito**: Ubicación de certificados TLS en runtime
   - **Referencia**: ClinicOsCertificatePaths.cs líneas 53-54
   - **Estado**: Referencia de runtime, NO de build
   - **Justificación**: Directorio de datos de aplicación Windows estándar

2. **C:\ProgramData\SoftwareOS\ClinicOS\Licensing\certs\**
   - **Propósito**: Ubicación de certificados de licencia en runtime
   - **Referencia**: ClinicOsCertificatePaths.cs líneas 44-45
   - **Estado**: Referencia de runtime, NO de build
   - **Justificación**: Directorio de datos de aplicación Windows estándar

#### Referencias a Scripts Externos (Documentación, NO Código)
1. **scripts/security/rotation/New-ClinicOsPostgresTlsCertificate.ps1**
   - **Propósito**: Script PowerShell para generar certificados TLS
   - **Referencia**: PostgresProcessManager.cs línea 164 (comentario de error)
   - **Estado**: Referencia en mensaje de error, NO dependency de código
   - **Justificación**: Documentación de proceso externo de seguridad

#### Referencias a Variables de Entorno (Configuración Opcional)
1. **CLINICOS_POSTGRES_TLS_DIR**
   - **Propósito**: Override de ubicación de certificados TLS
   - **Referencia**: PostgresProcessManager.cs (vía ClinicOsCertificatePaths)
   - **Estado**: Opcional - NO requerido si existe ubicación default
   - **Justificación**: Flexibilidad de deployment

2. **CLINICOS_ALLOW_FAKE_POSTGRES**
   - **Propósito**: Permitir modo test sin PostgreSQL real
   - **Referencia**: PostgresProcessManager.cs línea 60
   - **Estado**: Opcional - Solo para testing
   - **Justificación**: Facilitar pruebas unitarias

#### Referencias a Installer Assets (Build Conditionales)
1. **..\..\installer-assets\public-certificates\ClinicOS_LicenseSigning_V2.cer**
   - **Propósito**: Certificado público de licencia para distribución
   - **Referencia**: OS.Presentation.csproj línea 95
   - **Condición**: `Condition="Exists(...)"`
   - **Estado**: REFENCIA CONDICIONAL - NO bloquea build
   - **Justificación**: Certificado público puede embeberse o proporcionarse por instalador

#### Conclusión
Todas las referencias externas son:
- ✅ Intencionales (por diseño de seguridad o deployment)
- ✅ Documentadas (en código o documentación)
- ✅ No bloqueantes (condicionales u opcionales)
- ✅ Justificadas (seguridad, estándares de Windows, flexibilidad)

NO existen referencias externas ocultas o no documentadas que bloqueen la reconstrucción desde el repositorio canónico.

---

## ESTADO DE POSTGRESQL EN REPOSITORIO CANÓNICO

### Componentes Presentes ✅
- [x] PostgreSQL Portable Binaries (completo)
- [x] PostgreSQL Data Directory Template (completo)
- [x] Configuraciones base (postgresql.conf, pg_hba.conf)
- [x] Hash de integridad (binaries.sha256)
- [x] Estructura de directorios completa
- [x] Scripts de soporte (PostgreSQL-Start.bat, PostgreSQL-Stop.bat, etc.)

### Componentes Ausentes ❌ (Por Diseño)
- [ ] PostgreSQL TLS Certificates (material de seguridad externo)
- [ ] Directorio de certificados poblado (intencionalmente vacío)

### Referencias Externas
- [x] ProgramData (runtime, NO build)
- [x] Scripts de seguridad (documentación, NO código)
- [x] Variables de entorno (opcionales)

---

## CAPACIDAD DE RECONSTRUCCIÓN

### Desde el Repositorio Canónico
- **Binarios**: 100% reconstruible
- **Data Directory**: 100% reconstruible
- **Configuraciones**: 100% reconstruible (algunas generadas dinámicamente)
- **Certificados TLS**: 0% reconstruible (requiere fuente externa por seguridad)

### Con Fuente Externa de Certificados
- **PostgreSQL completo**: 100% funcional

---

## CONCLUSIÓN FASE 5

### Autosuficiencia de PostgreSQL
✅ **PARCIALMENTE AUTOSUFICIENTE**
- Todos los componentes técnicos de PostgreSQL están en el repositorio
- Solo faltan certificados TLS por diseño de seguridad
- Las referencias externas son intencionales y no bloqueantes

### Bloqueadores
⚠ **ÚNICO BLOQUEADOR**: Certificados TLS PostgreSQL
- Requeridos para conexiones SSL/TLS
- Deben proporcionarse externamente por política de seguridad
- NO impide compilación, solo operación segura

### Observaciones
- La arquitectura está bien diseñada: separación de seguridad del repositorio
- PostgreSQL portable está completamente incluido (60 MB de binarios)
- El sistema puede funcionar sin certificados (SSL Mode=Disable), pero no es recomendado para producción
- Los certificados pueden generarse con script documentado externamente

### Próxima Acción
Auditoría de DI y arranque de aplicación

---

**FIN DE FASE 5**
