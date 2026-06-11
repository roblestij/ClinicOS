# CAUSA_RAIZ_POSTGRESQL.md

**Fecha**: 2026-06-10
**Repositorio**: E:\Clinic_OS\Clinic_OS_CANON
**Objetivo**: Determinar el primer error fatal real que provoca que postgres.exe termine

---

## EVIDENCIA COMPLETA DEL ERROR FATAL

### Comando Ejecutado (Idéntico al Flujo de ClinicOS)
```powershell
cd 'E:\Clinic_OS\Clinic_OS_CANON\src\Infrastructure\Database\pg_bin'
& .\postgres.exe -D '..\pg_data' -p 5432 -c listen_addresses=127.0.0.1 -c ssl=on -c ssl_cert_file='C:\ProgramData\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2\server.crt' -c ssl_key_file='C:\ProgramData\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2\server.key' -c hba_file='..\pg_data\pg_hba.conf'
```

### Stdout Completo
```
(Vacío - sin salida stdout)
```

### Stderr Completo
```
FATAL:  could not open directory "/lib": No such file or directory

HINT:  This may indicate an incomplete PostgreSQL installation, or that the file 
"E:/Clinic_OS/Clinic_OS_CANON/src/Infrastructure/Database/pg_bin/postgres.exe" has been moved away from its proper location.
```

### Exit Code
```
1
```

---

## PRIMER ERROR FATAL

**Error Exacto**:
```
FATAL: could not open directory "/lib": No such file or directory
```

**Archivo Involucrado**:
```
src\Infrastructure\Database\pg_bin\postgres.exe
```

**Ruta Involucrada**:
```
/lib (ruta interna hardcoded en postgres.exe)
```

**Componente Responsable**:
```
PostgreSQL 16.1 portable (binario postgres.exe)
```

---

## ANÁLISIS DE LA CAUSA

### 1. Ruta Interna Hardcoded en Binario
El error indica que postgres.exe tiene internamente una ruta hardcoded "/lib" que corresponde a la estructura de directorios de Linux, no de Windows.

**Evidencia**:
- La ruta "/lib" es una ruta estilo Linux (absoluta desde root)
- Todas las DLLs necesarias están presentes en el mismo directorio que postgres.exe
- El binario está buscando una estructura que no existe en el deployment actual

### 2. Estructura de Directorios Incorrecta
La estructura actual en el repositorio es:
```
src\Infrastructure\Database\
├── pg_bin\
│   ├── postgres.exe (binario principal)
│   ├── pg_ctl.exe
│   ├── initdb.exe
│   ├── libcrypto-3-x64.dll
│   ├── libssl-3-x64.dll
│   ├── libpq.dll
│   └── [otras DLLs necesarias]
└── pg_bin\pgsql\
    ├── lib\ (archivos .lib estáticos, no .dll)
    ├── data\
    ├── include\
    ├── share\
    ├── PostgreSQL-Start.bat
    └── PostgreSQL-Stop.bat
```

**Problema**:
- postgres.exe espera encontrar "/lib" relativo a su ubicación
- Las librerías están dispersas entre pg_bin (DLLs) y pg_bin\pgsql\lib (archivos .lib estáticos)
- El script PostgreSQL-Start.bat espera "%CD%\bin\pg_ctl" pero no existe pgsql\bin\

### 3. Archivos de Configuración con Rutas Inválidas
El archivo `src\Infrastructure\Database\pg_data\postgresql.conf` contiene rutas hardcoded a una ubicación que no existe:

```conf
ssl_cert_file = 'E:/Software-OS-main/Software-OS-main/ClinicOS/src/Infrastructure/Database/certificates/server.crt'
ssl_key_file = 'E:/Software-OS-main/Software-OS-main/ClinicOS/src/Infrastructure/Database/certificates/server.key'
```

**Problema**:
- Estas rutas apuntan a una estructura de directorios diferente
- Los archivos de certificados no existen en el repositorio
- Aunque el código sobrescribe estas configuraciones con parámetros de línea de comando, el error ocurre antes de que la sobrescritura tenga efecto

### 4. Certificados TLS Ausentes
Los certificados TLS requeridos no existen:

**Ubicación Esperada**:
```
C:\ProgramData\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2\
├── ClinicOS_PostgresTls_V2.crt
└── ClinicOS_PostgresTls_V2.key
```

**Estado**:
- Directorio no existe
- Archivos no existen
- Código de ClinicOS intenta usar estas rutas en runtime

---

## CLASIFICACIÓN DEL ERROR

### Categoría: CONFIGURACIÓN DE DIRECTORIOS

**Tipo**: Estructura de directorios incorrecta para PostgreSQL portable

**Subtipo**: Binario compilado con rutas internas incompatibles con deployment actual

**Severidad**: CRÍTICA - Impide cualquier operación de PostgreSQL

---

## EVIDENCIA VERIFICABLE

### 1. Salida de Error Capturada
**Archivo**: `E:\Clinic_OS\Clinic_OS_CANON\postgres_error.txt`
**Contenido**:
```
postgres.exe : FATAL:  could not open directory "/lib": No such file or directory
En línea: 1 Carácter: 71
+ ... se\pg_bin'; & .\postgres.exe -D '..\pg_data' -p 5432 -c listen_addres ...
+                 ~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~
    + CategoryInfo          : NotSpecified: (FATAL: could n...le or directory:String) [], RemoteException
    + FullyQualifiedErrorId: NativeCommandError
 
HINT:  This may indicate an incomplete PostgreSQL installation, or that the file 
"E:/Clinic_OS/Clinic_OS_CANON/src/Infrastructure/Database/pg_bin/postgres.exe" has been moved away from its proper location.
```

### 2. Estructura de Directorios Actual
**Comando**: `dir src\Infrastructure\Database\pg_bin`
**Resultado**:
- Binarios PostgreSQL presentes (postgres.exe, pg_ctl.exe, initdb.exe, etc.)
- DLLs necesarias presentes (libcrypto-3-x64.dll, libssl-3-x64.dll, libpq.dll, etc.)
- Subdirectorio pgsql\ con estructura incompleta

### 3. Archivo de Configuración postgresql.conf
**Ruta**: `src\Infrastructure\Database\pg_data\postgresql.conf`
**Líneas 4-5**:
```conf
ssl_cert_file = 'E:/Software-OS-main/Software-OS-main/ClinicOS/src/Infrastructure/Database/certificates/server.crt'
ssl_key_file = 'E:/Software-OS-main/Software-OS-main/ClinicOS/src/Infrastructure/Database/certificates/server.key'
```

### 4. Script de Arranque PostgreSQL
**Ruta**: `src\Infrastructure\Database\pg_bin\pgsql\PostgreSQL-Start.bat`
**Línea 25**:
```batch
"%CD%\bin\pg_ctl" start -D "%RutaCluster%"
```
**Problema**: Espera `pgsql\bin\pg_ctl.exe` pero no existe ese directorio

### 5. Versión de PostgreSQL
**Comando**: `src\Infrastructure\Database\pg_bin\postgres.exe --version`
**Resultado**: `postgres (PostgreSQL) 16.1`

---

## COMPONENTE RESPONSABLE

**Principal**: `postgres.exe` (binario compilado de PostgreSQL 16.1)

**Causa Raíz**: El binario postgres.exe fue compilado con rutas internas que esperan una estructura de directorios específica (/lib) que no existe en el deployment actual en el repositorio.

**Factor Contribuyente 1**: Estructura de directorios desorganizada - binarios y librerías están en ubicaciones incorrectas

**Factor Contribuyente 2**: Archivo postgresql.conf con rutas hardcoded a certificados inexistentes

**Factor Contribuyente 3**: Scripts por lotes que esperan una estructura de directorios diferente (pgsql\bin\)

---

## DIAGNÓSTICO FINAL

**No es un problema de**:
- ✗ Certificados TLS (el error ocurre antes de validar certificados)
- ✗ Timezone (no hay mención de timezone en el error)
- ✗ Permisos (no hay mención de permisos en el error)
- ✗ Data directory corrupto (el error ocurre antes de validar el data directory)
- ✗ Versión incompatible (PostgreSQL 16.1 es compatible con el sistema)

**Es un problema de**:
- ✓ Estructura de directorios incorrecta para PostgreSQL portable
- ✓ Binario compilado con rutas internas incompatibles
- ✓ Desorganización de archivos de PostgreSQL portable

---

## CORRESPONDENCIA CON POSTGRESQLCANON.MD

**Diferencia Importante**:
En mi auditoría anterior (POSTGRESQL_CANON.md), concluí que "PostgreSQL portable está completamente incluido" basándome en la presencia de archivos binarios. Sin embargo, la ejecución real revela que aunque los archivos están presentes, la estructura de directorios es incorrecta, lo que impide que postgres.exe funcione.

**Corrección Necesaria**:
La presencia de archivos binarios NO es suficiente. PostgreSQL portable requiere una estructura de directorios específica que el binario espera internamente. El repositorio tiene los archivos pero NO la estructura correcta.

---

## CONCLUSIÓN

**Primer Error Fatal**: `FATAL: could not open directory "/lib": No such file or directory`

**Causa Raíz**: Estructura de directorios incorrecta para PostgreSQL portable - el binario postgres.exe espera una estructura interna que no existe en el deployment actual.

**Componente Responsable**: Binario postgres.exe (PostgreSQL 16.1) compilado con rutas internas incompatibles.

**Evidencia Verificable**: Salida de error capturada en archivo postgres_error.txt, estructura de directorios verificada, archivos de configuración analizados.

**Sin Correcciones**: Conforme a instrucciones, no se realizaron correcciones, solo diagnóstico de la causa raíz.

---

**FIN DE DIAGNÓSTICO**
