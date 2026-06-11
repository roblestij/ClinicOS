# DEPENDENCIAS_REALES_CANON.md

**Fecha**: 2026-06-10
**Repositorio**: E:\Clinic_OS\Clinic_OS_CANON
**Objetivo**: Inventario de dependencias reales para runtime

---

## CLASIFICACIÓN

- **CRÍTICA**: Requerida obligatoriamente para runtime
- **IMPORTANTE**: Requerida para funcionalidad completa pero puede tener workarounds
- **OPCIONAL**: Mejoras opcionales o configuración alternativa disponible

---

## 1. DEPENDENCIAS DE COMPILACIÓN

### CRÍTICAS

#### .NET 8.0 SDK
- **Tipo**: SDK de desarrollo
- **Versión**: 8.0
- **Fuente**: Microsoft (externa al repositorio)
- **Estado**: ✓ Disponible en entorno de compilación
- **Observación**: TargetFramework net8.0 y net8.0-windows

### NuGet Packages (Todos)
- **Tipo**: Paquetes de terceros
- **Fuente**: NuGet.org (feed público)
- **Estado**: ✓ Restaurados exitosamente (FASE 2)
- **Total**: ~34 paquetes directos + dependencias transitivas
- **Observación**: Todas las dependencias de compilación están disponibles en feeds públicos

---

## 2. DEPENDENCIAS DE RUNTIME - POSTGRESQL

### CRÍTICAS

#### PostgreSQL Portable Binaries
- **Archivos requeridos**:
  - `postgres.exe` (ejecutable principal)
  - `pg_isready.exe` (utilidad de verificación)
  - `pg_initdb.exe` (inicialización de cluster)
  - `pg_ctl.exe` (control de servicio)
  - Y otros binarios de PostgreSQL

- **Rutas esperadas** (según PostgresProcessManager.cs):
  - Configurable vía parámetro `binDirectory`
  - Por defecto: relativo al directorio de aplicación
  - Referenciado en csproj: `Database\pg_bin\`

- **Estado**: ❌ NO VERIFICADO en repositorio
- **Validación**: 
  - OS.Infrastructure.csproj líneas 45-49: Target "ValidatePostgresPortableForPublish"
  - OS.Presentation.csproj líneas 100-104: Target "ValidatePostgresPortableForDistributablePublish"
  - SOLO se validan en `dotnet publish`, NO en `dotnet build`

- **Hash de integridad**:
  - Archivo: `binaries.sha256`
  - Ubicación esperada: `Database\pg_bin\binaries.sha256`
  - Propósito: Validar integridad de binaries PostgreSQL
  - Estado: ❌ NO VERIFICADO

- **Fuente esperada**: PostgreSQL Portable (distribution binaria externa)
- **Clasificación**: **CRÍTICA**

#### PostgreSQL Data Directory Template
- **Archivos requeridos**:
  - `PG_VERSION` (archivo de versión)
  - Estructura de directorios template
  - Archivos de configuración base

- **Rutas esperadas**:
  - Configurable vía parámetro `dataDirectory`
  - Por defecto: relativo al directorio de aplicación
  - Referenciado en csproj: `Database\pg_data\`

- **Estado**: ❌ NO VERIFICADO en repositorio
- **Validación**: 
  - OS.Infrastructure.csproj línea 48: Target "ValidatePostgresPortableForPublish" espera `Database\pg_data\PG_VERSION`
  - OS.Presentation.csproj línea 103: Target "ValidatePostgresPortableForDistributablePublish" espera `..\Infrastructure\Database\pg_data\PG_VERSION`

- **Propósito**: Template para inicializar cluster PostgreSQL
- **Fuente esperada**: Template de data directory externo
- **Clasificación**: **CRÍTICA**

#### PostgreSQL TLS Certificates
- **Archivos requeridos**:
  - `ClinicOS_PostgresTls_V2.crt` (certificado público)
  - `ClinicOS_PostgresTls_V2.key` (clave privada)

- **Rutas esperadas** (según ClinicOsCertificatePaths.cs):
  - Raíz: `C:\ProgramData\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2\`
  - Certificado: `C:\ProgramData\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2\ClinicOS_PostgresTls_V2.crt`
  - Clave privada: `C:\ProgramData\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2\ClinicOS_PostgresTls_V2.key`

- **Alternativa** (variable de entorno):
  - `CLINICOS_POSTGRES_TLS_DIR` puede overridear la ruta

- **Validación**: PostgresProcessManager.cs líneas 163-167
- **Estado**: ❌ NO EXISTE en repositorio (intencional - material privado)
- **Generación**: `scripts/security/rotation/New-ClinicOsPostgresTlsCertificate.ps1` (fuera del repositorio)
- **Clasificación**: **CRÍTICA**

---

## 3. DEPENDENCIAS DE RUNTIME - LICENCIAMIENTO

### CRÍTICAS

#### License Signing Certificate V2 - Pública
- **Archivo**: `ClinicOS_LicenseSigning_V2.cer`
- **Propósito**: Validar firma criptográfica de licencias
- **Rutas esperadas**:
  - En runtime: `C:\ProgramData\SoftwareOS\ClinicOS\Licensing\certs\ClinicOS_LicenseSigning_V2.cer`
  - Alternativa: Directorio relativo `certificates\ClinicOS_LicenseSigning_V2.cer`

- **Estado en repositorio**:
  - OS.Presentation.csproj línea 95: Referencia condicional a `..\..\installer-assets\public-certificates\ClinicOS_LicenseSigning_V2.cer`
  - Infrastructure/Security/Resources/public_key.pem: Clave pública embebida (backup)

- **Observación**: Existe clave pública embebida como fallback
- **Clasificación**: **CRÍTICA**

#### License Signing Certificate V2 - Privada
- **Archivo**: `ClinicOS_LicenseSigning_V2.pfx`
- **Propósito**: Firmar licencias (solo herramienta LicenseIssuerCli)
- **Ruta esperada**: `C:\ProgramData\SoftwareOS\ClinicOS\Secrets\license-signing-v2\ClinicOS_LicenseSigning_V2.pfx`
- **Estado**: ❌ NO EXISTE en repositorio (intencional - material privado)
- **Uso**: Solo por herramienta LicenseIssuerCli (fuera de aplicación principal)
- **Clasificación**: **CRÍTICA** (para emisión de licencias)

### IMPORTANTES

#### License File (.key)
- **Archivo**: `ClinicOS.key` (o según configuración)
- **Propósito**: Definir comportamiento de licencia en runtime
- **Ruta esperada**: `C:\ProgramData\SoftwareOS\ClinicOS\Licensing\ClinicOS.key`
- **Configuración**: appsettings.Production.json línea 55
- **Estado**: ❌ Generado externamente por herramienta LicenseIssuerCli
- **Clasificación**: **IMPORTANTE**

#### License State File
- **Archivo**: `license.state` (o según configuración)
- **Propósito**: Persistir estado de validación de licencia
- **Ruta esperada**: `C:\ProgramData\SoftwareOS\ClinicOS\Licensing\license.state`
- **Configuración**: appsettings.Production.json línea 56
- **Estado**: ❌ Generado en runtime por aplicación
- **Clasificación**: **IMPORTANTE**

---

## 4. DEPENDENCIAS DE RUNTIME - CODE SIGNING

### OPCIONALES

#### Code Signing Certificate V2
- **Archivo**: `ClinicOS_CodeSigning_V2.pfx`
- **Propósito**: Firmar ejecutables para distribución
- **Ruta esperada**: `C:\ProgramData\SoftwareOS\ClinicOS\Secrets\code-signing-v2\ClinicOS_CodeSigning_V2.pfx`
- **Estado**: ❌ NO EXISTE en repositorio (intencional - material privado)
- **Uso**: Solo en pipeline de build/release (fuera de aplicación runtime)
- **Clasificación**: **OPCIONAL** (para firma de distribución)

---

## 5. DEPENDENCIAS DE RUNTIME - DIRECTORIOS

### CRÍTICAS

#### ProgramData Root
- **Ruta**: `C:\ProgramData\SoftwareOS\ClinicOS\`
- **Propósito**: Directorio raíz de datos de aplicación
- **Subdirectorios requeridos**:
  - `Secrets\` (certificados privados)
  - `Licensing\` (archivos de licencia)
  - `Logs\` (archivos de log)
  - `Backups\` (backups de base de datos)
  - `Cache\` (caché de reports y datos temporales)

- **Estado**: ❌ Creado en runtime por aplicación
- **Permisos**: Requiere permisos de escritura en ProgramData
- **Clasificación**: **CRÍTICA**

---

## 6. DEPENDENCIAS DE RUNTIME - CONFIGURACIÓN

### IMPORTANTES

#### appsettings.json
- **Archivo**: `appsettings.json`
- **Ubicación**: Directorio de aplicación (copiado por build)
- **Estado**: ✓ Existe en repositorio
- **Propósito**: Configuración de desarrollo
- **Clasificación**: **IMPORTANTE**

#### appsettings.Production.json
- **Archivo**: `appsettings.Production.json`
- **Ubicación**: Directorio de aplicación (copiado por build)
- **Estado**: ✓ Existe en repositorio
- **Propósito**: Configuración de producción
- **Observaciones**:
  - Contiene rutas absolutas a `C:\ProgramData\SoftwareOS\ClinicOS\`
  - Referencia variables de entorno `${SECURE:*}` para credenciales
- **Clasificación**: **IMPORTANTE**

---

## 7. DEPENDENCIAS DE RUNTIME - SISTEMA OPERATIVO

### CRÍTICAS

#### Windows
- **Versión mínima**: Windows 10 o superior
- **Arquitectura**: x64 (implícita por binarios PostgreSQL)
- **Estado**: ❌ Requerido para OS.Presentation (net8.0-windows)
- **Motivo**: WPF no soportado en Linux/Mac
- **Clasificación**: **CRÍTICA**

#### .NET 8.0 Runtime
- **Versión**: 8.0
- **Arquitectura**: x64
- **Estado**: ❌ Requerido en máquina target
- **Instalación**: Via installer o redistributable
- **Clasificación**: **CRÍTICA**

---

## 8. REFERENCIAS ABSOLUTAS

### CRÍTICAS

#### C:\ProgramData\SoftwareOS\ClinicOS\
- **Tipo**: Directorio raíz de datos
- **Referenciado en**:
  - ClinicOsCertificatePaths.cs líneas 26-30
  - appsettings.Production.json líneas 31, 54, 81, 115

- **Subdirectorios críticos**:
  - `C:\ProgramData\SoftwareOS\ClinicOS\Secrets\` (certificados)
  - `C:\ProgramData\SoftwareOS\ClinicOS\Licensing\` (licencias)
  - `C:\ProgramData\SoftwareOS\ClinicOS\Logs\` (logs)
  - `C:\ProgramData\SoftwareOS\ClinicOS\Backups\` (backups)
  - `C:\ProgramData\SoftwareOS\ClinicOS\Cache\Reports\` (reports)

- **Estado**: ❌ NO EXISTE hasta ser creado por aplicación
- **Clasificación**: **CRÍTICA**

---

## 9. VARIABLES DE ENTORNO

### OPCIONALES

#### CLINICOS_ALLOW_FAKE_POSTGRES
- **Valor**: "1"
- **Propósito**: Permitir modo test sin PostgreSQL real
- **Uso**: PostgresProcessManager.cs línea 60
- **Estado**: ❌ No configurado por defecto
- **Clasificación**: **OPCIONAL** (solo para testing)

#### CLINICOS_POSTGRES_TLS_DIR
- **Valor**: Ruta a directorio de certificados TLS
- **Propósito**: Overridear ubicación de certificados PostgreSQL
- **Uso**: PostgresProcessManager.cs (vía ClinicOsCertificatePaths)
- **Estado**: ❌ No configurado por defecto
- **Clasificación**: **OPCIONAL**

#### SECURE:DefaultConnection_Username
- **Valor**: Username de base de datos
- **Propósito**: Credencial de conexión a base de datos
- **Uso**: appsettings.Production.json línea 3
- **Estado**: ❌ No configurado por defecto
- **Clasificación**: **OPCIONAL** (usar valor por defecto o configurar)

#### SECURE:DefaultConnection_Password
- **Valor**: Password de base de datos
- **Propósito**: Credencial de conexión a base de datos
- **Uso**: appsettings.Production.json línea 3
- **Estado**: ❌ No configurado por defecto
- **Clasificación**: **OPCIONAL** (usar valor por defecto o configurar)

---

## 10. ARCHIVOS FUERA DEL REPOSITORIO

### CRÍTICAS

#### PostgreSQL Portable (distribution completa)
- **Contenido**: Binarios completos de PostgreSQL
- **Ubicación esperada**: Fuera del repositorio (adjunto en distribución)
- **Estado**: ❌ NO EN REPOSITORIO
- **Motivo**: Tamaño y licensing de PostgreSQL
- **Clasificación**: **CRÍTICA**

#### PostgreSQL TLS Certificates
- **Archivos**: 
  - `ClinicOS_PostgresTls_V2.crt`
  - `ClinicOS_PostgresTls_V2.key`
- **Ubicación esperada**: `C:\ProgramData\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2\`
- **Estado**: ❌ NO EN REPOSITORIO (material privado)
- **Motivo**: Seguridad - claves privadas nunca en repositorio
- **Clasificación**: **CRÍTICA**

#### License Signing Private Key
- **Archivo**: `ClinicOS_LicenseSigning_V2.pfx`
- **Ubicación esperada**: `C:\ProgramData\SoftwareOS\ClinicOS\Secrets\license-signing-v2\`
- **Estado**: ❌ NO EN REPOSITORIO (material privado)
- **Motivo**: Seguridad - clave privada de firma
- **Clasificación**: **CRÍTICA** (para emisión de licencias)

### IMPORTANTES

#### License Signing Public Certificate
- **Archivo**: `ClinicOS_LicenseSigning_V2.cer`
- **Ubicación esperada**: 
  - `C:\ProgramData\SoftwareOS\ClinicOS\Licensing\certs\` (runtime)
  - `installer-assets\public-certificates\` (distribución)
  - `Infrastructure\Security\Resources\public_key.pem` (backup embebido)
- **Estado**: ⚠ Backup embebido existe, pero archivo externo preferido
- **Motivo**: Seguridad - distribución separada
- **Clasificación**: **IMPORTANTE**

#### License Files (.key)
- **Archivos**: ClinicOS.key (y variantes)
- **Ubicación esperada**: `C:\ProgramData\SoftwareOS\ClinicOS\Licensing\`
- **Estado**: ❌ NO EN REPOSITORIO
- **Motivo**: Generado por herramienta externa LicenseIssuerCli
- **Clasificación**: **IMPORTANTE**

### OPCIONALES

#### Code Signing Certificate
- **Archivo**: `ClinicOS_CodeSigning_V2.pfx`
- **Ubicación esperada**: `C:\ProgramData\SoftwareOS\ClinicOS\Secrets\code-signing-v2\`
- **Estado**: ❌ NO EN REPOSITORIO (material privado)
- **Motivo**: Seguridad - clave privada de code signing
- **Clasificación**: **OPCIONAL** (solo para firma de ejecutables en distribución)

---

## 11. RESUMEN POR CATEGORÍA

### CRÍTICAS (Requeridas para runtime básico)
1. .NET 8.0 Runtime
2. Windows 10+ OS
3. PostgreSQL Portable Binaries (postgres.exe, pg_isready.exe, etc.)
4. PostgreSQL Data Directory Template (PG_VERSION)
5. PostgreSQL TLS Certificates (V2)
6. License Signing Public Certificate (V2)
7. ProgramData Directory Structure (C:\ProgramData\SoftwareOS\ClinicOS\)

### IMPORTANTES (Requeridas para funcionalidad completa)
1. appsettings.json
2. appsettings.Production.json
3. License File (.key)
4. License State File (license.state)
5. Backup Directory
6. Logs Directory
7. Cache Directory

### OPCIONALES (Mejoras o configuración alternativa)
1. Code Signing Certificate (para firma de distribución)
2. License Signing Private Key (solo para herramienta de emisión)
3. Variables de entorno alternativas
4. CLINICOS_ALLOW_FAKE_POSTGRES (modo test)

---

## 12. DEPENDENCIAS QUE FALTAN EN REPOSITORIO

### Confirmadas Ausentes
1. ❌ PostgreSQL Portable (binarios completos)
2. ❌ PostgreSQL Data Directory Template
3. ❌ PostgreSQL TLS Certificates (V2)
4. ❌ License Signing Private Key (V2)
5. ❌ Code Signing Certificate (V2)
6. ❌ License Files (.key)

### Presentes como Fallback
1. ✓ License Signing Public Certificate (embebida como public_key.pem)
2. ✓ Certificados revocados (lista en docs/security/REVOKED-CERTIFICATE-THUMBPRINTS.json)

### Justificación de Ausencias
- **PostgreSQL Portable**: Tamaño y licensing externo
- **Certificados Privados**: Política de seguridad - material privado nunca en repositorio
- **License Files**: Generados externamente por herramienta LicenseIssuerCli
- **Code Signing**: Solo para pipeline de distribución, no para runtime

---

## CONCLUSIÓN FASE 4

### Autosuficiencia de Compilación
✓ **PARCIALMENTE AUTOSUFICIENTE**
- Todo el código fuente compila sin dependencias externas
- Todas las dependencias NuGet están en feeds públicos
- NO requiere archivos externos para compilación

### Autosuficiencia de Runtime
❌ **NO AUTOSUFICIENTE**
- Requiere PostgreSQL Portable (binarios externos)
- Requiere certificados TLS PostgreSQL (externos)
- Requiere certificados de licencia (externos)
- Requiere archivos de licencia (generados externamente)
- Requiere estructura de directorios ProgramData (creada en runtime)

### Bloqueadores Principales
1. **PostgreSQL Portable** - Binarios no en repositorio
2. **PostgreSQL TLS Certificates** - Material de seguridad externo
3. **License Signing Certificate** - Material de seguridad externo
4. **License Files** - Generados por herramienta externa

### Observaciones
- El diseño arquitectónico INTENCIONALMENTE separa material de seguridad del repositorio
- Los materiales faltantes son proporcionados por:
  - Instalador (PostgreSQL Portable)
  - Pipeline de seguridad (certificados)
  - Herramienta LicenseIssuerCli (licencias)
  - Runtime (directorios ProgramData)

### Próxima Acción
Auditoría específica de PostgreSQL

---

**FIN DE FASE 4**
