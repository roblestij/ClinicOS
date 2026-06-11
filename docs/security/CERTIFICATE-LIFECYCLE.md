# Ciclo de vida de certificados ClinicOS (V2)

**Versión:** 2.0 — Post-rotación Mayo 2026  
**Estado distribución:** ⛔ Ver `DISTRIBUTION-HOLD.md` en la raíz del repositorio

## 1. Separación obligatoria (tres cadenas independientes)

| Cadena | Propósito | Privado | Público en cliente |
|--------|-----------|---------|-------------------|
| **License signing V2** | Firmar archivos `ClinicOS.key` | `ClinicOS_LicenseSigning_V2.pfx` | `ClinicOS_LicenseSigning_V2.cer` |
| **Code signing V2** | Firmar `.exe` / instalador | `ClinicOS_CodeSigning_V2.pfx` o cert en Windows Store | N/A (Authenticode) |
| **PostgreSQL TLS V2** | `localhost:5432` embebido | `ClinicOS_PostgresTls_V2.key` | `ClinicOS_PostgresTls_V2.crt` |

**Prohibido** reutilizar `ClinicOS_CodeSigning.pfx`, `SoftwareOS_Compliance.*` o contraseñas históricas del repositorio.

---

## 2. Ubicaciones (fuera del repositorio)

```
%ProgramData%\SoftwareOS\ClinicOS\
├── Secrets\
│   ├── license-signing-v2\
│   │   ├── ClinicOS_LicenseSigning_V2.pfx      ← SOLO estación emisora
│   │   ├── ClinicOS_LicenseSigning_V2.cer
│   │   └── rotation-manifest.json
│   ├── code-signing-v2\
│   │   └── ClinicOS_CodeSigning_V2.pfx
│   └── postgres-tls-v2\
│       ├── ClinicOS_PostgresTls_V2.crt
│       └── ClinicOS_PostgresTls_V2.key
├── Licensing\certs\
│   └── ClinicOS_LicenseSigning_V2.cer          ← copia para validación cliente
└── Backups\certificate-secrets\                 ← respaldos cifrados (ver §6)
```

Credencial DPAPI (máquina emisora):

- Archivo: `%LocalAppData%\SoftwareOS\ClinicOS\Credentials\secure_credentials.dat`
- Clave: `LicenseSigning_PfxPassword`

---

## 3. Emisión (primera vez o nueva estación)

### 3.1 Rotación completa automatizada

```powershell
Set-ExecutionPolicy -Scope Process Bypass
cd <repo>\scripts\security\rotation
.\Invoke-FullCertificateRotation.ps1 -AcceptRotationRisk
```

Genera las tres cadenas V2, instala `.cer` en clientes, registra thumbprints y **no escribe PFX en el repo**.

### 3.2 Solo licencias (emisión de `.key`)

```powershell
.\New-ClinicOsLicenseSigningCertificate.ps1
.\Install-ClinicOsSigningSecrets.ps1
```

Emitir licencia (desde herramienta/admin con PFX + DPAPI configurado):

- Usar `LicenseKeyIssuer.CreateMachineBoundKey` con ruta `GetLicenseSigningPrivatePath()`.

### 3.3 Copiar certificado público al build (sin PFX)

```powershell
.\Export-LicensePublicCertificateForBuild.ps1 -Destination "<repo>\installer-assets\public-certificates"
```

Solo el `.cer` puede copiarse al pipeline de build. **Nunca** el `.pfx`.

---

## 4. Rotación programada

| Evento | Acción |
|--------|--------|
| Anual o tras incidente | Ejecutar `Invoke-FullCertificateRotation.ps1` |
| Nueva estación emisora | `Install-ClinicOsSigningSecrets.ps1` + restaurar backup §6 |
| Cambio de thumbprint Postgres | Actualizar `appsettings.json` → `PostgreSQL:CertificateThumbprint` |

Pasos:

1. Generar V{n+1} en carpeta `license-signing-v{n+1}` (script incrementa sufijo si se pasa `-NewGeneration`).
2. Agregar thumbprint antiguo a `docs/security/REVOKED-CERTIFICATE-THUMBPRINTS.json` y `ClinicOsCertificatePaths.RevokedThumbprints`.
3. Re-firmar licencias activas para clientes (proceso comercial).
4. Redistribuir solo `.cer` público.
5. Actualizar instaladores tras quitar `DISTRIBUTION-HOLD.md`.

---

## 5. Revocación

### 5.1 Material comprometido (Mayo 2026)

Ejecutar:

```powershell
.\Revoke-CompromisedCertificates.ps1
.\Get-CompromisedThumbprints.ps1   # registra en REVOKED-CERTIFICATE-THUMBPRINTS.json
```

Eliminar de:

- Windows Certificate Store (CurrentUser/My, LocalMachine si se importó)
- Copias en `cert/`, `certificates/`, `Output/`, `publish/`
- Historial git (§5.3)

### 5.2 Revocación operativa de una licencia cliente

- Campo `Revoked` en payload `.key` (requiere reemisión firmada) **o**
- Lista de revocación en servidor LAN (FASE 7) **o**
- Bloqueo por expiración / solo lectura (comportamiento actual).

### 5.3 Purgar historial Git

```powershell
.\Remove-CompromisedSecretsFromGitHistory.ps1 -RepositoryPath "<ruta-repo>"
```

Requiere `git filter-repo` o instrucciones BFG incluidas en el script.  
**Después:** `git push --force` a todos los remotos y rotar credenciales Git (PAT expuesto en remotes).

---

## 6. Respaldo seguro y recuperación

### Respaldo

```powershell
.\Backup-ClinicOsCertificateSecrets.ps1 -Destination "D:\OfflineBackup\ClinicOS-Certs" -EncryptionPassword (Read-Host -AsSecureString)
```

- Copia `Secrets\` completo + export del almacén DPAPI de emisión (misma máquina).
- Guardar en medio offline cifrado (BitLocker + ZIP con contraseña fuerte).

### Recuperación

```powershell
.\Restore-ClinicOsCertificateSecrets.ps1 -Source "D:\OfflineBackup\ClinicOS-Certs"
.\Install-ClinicOsSigningSecrets.ps1
```

Validar con test de firma de licencia de prueba en HWID de laboratorio.

---

## 7. Variables de entorno

| Variable | Uso |
|----------|-----|
| `SOFTWAREOS_LICENSE_CERT_PATH` | Override ruta `.cer` público |
| `SOFTWAREOS_LICENSE_SIGNING_PFX_PATH` | Override PFX emisor |
| `CLINICOS_TEST_LICENSE_PFX_PATH` | Solo CI (fuera del repo) |
| `CLINICOS_TEST_LICENSE_PFX_PASSWORD` | Solo CI |

---

## 8. Checklist post-rotación

- [ ] PFX antiguos eliminados del disco y del índice git
- [ ] Historial git purgado
- [ ] PAT/credenciales Git rotadas
- [ ] `REVOKED-CERTIFICATE-THUMBPRINTS.json` actualizado
- [ ] Clientes reciben `ClinicOS_LicenseSigning_V2.cer`
- [ ] Licencias antiguas reemitidas con clave V2
- [ ] `DISTRIBUTION-HOLD.md` retirado solo tras sign-off

---

## 9. Referencias en código

- `ClinicOsCertificatePaths` — nombres y rutas V2
- `LicenseSigningCredentialKeys.PfxPassword` — clave DPAPI
- `LicenseService.LoadPublicCertificate()` — rechaza thumbprints revocados
