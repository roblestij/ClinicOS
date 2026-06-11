# FASE 0 — Política de certificados y secretos (ClinicOS)

**Autoridad:** Documento Maestro de Transformación v1.0  
**Estado:** Sustituido por guía completa → **[CERTIFICATE-LIFECYCLE.md](./CERTIFICATE-LIFECYCLE.md)**  
**Distribución:** ⛔ **[../../DISTRIBUTION-HOLD.md](../../DISTRIBUTION-HOLD.md)**

## Separación obligatoria de certificados

| Propósito | Tipo | Ubicación permitida | Nunca en repositorio |
|-----------|------|---------------------|----------------------|
| Firma de código (executables) | PFX | HSM / vault CI / máquina de build | Sí |
| Firma de licencias (.key) | PFX dedicado | `%ProgramData%\SoftwareOS\ClinicOS\certificates\` en estación emisora | Sí |
| TLS PostgreSQL embebido | server.crt + server.key | Plantilla pública en build; clave privada solo en paquete firmado de distribución | server.key en git |
| Validación licencia (cliente) | .cer público | `%ProgramData%` o `certificates\` en output | .pfx |

## Secretos revocados / eliminados del repo

- `cert/ClinicOS_CodeSigning.pfx` — **no debe versionarse**. Revocar y reemitir si estuvo expuesto.
- Contraseñas embebidas en código — **prohibidas**. Usar `ISecureCredentialService` (DPAPI).

## Variables de entorno (operación)

| Variable | Uso |
|----------|-----|
| `SOFTWAREOS_LICENSE_CERT_PATH` | Ruta al `.cer` público de validación |
| `SOFTWAREOS_LICENSE_SIGNING_PFX_PATH` | Solo estación emisora / admin LAN |
| `CLINICOS_TEST_LICENSE_PFX_PATH` | Solo CI/local para tests (opcional) |
| `CLINICOS_TEST_LICENSE_PFX_PASSWORD` | Solo CI/local para tests (opcional) |

## Credenciales DPAPI (`ISecureCredentialService`)

| Clave | Uso |
|-------|-----|
| `LicenseSigning_PfxPassword` | Contraseña del PFX de firma de licencias (solo admin) |

## SKUs Demo / Free (sin bypass de compilación)

- **Demo:** requiere `ClinicOS.key` firmado con edición `Demo` + NIP; semilla demo solo tras licencia válida.
- **Free:** requiere licencia firmada emitida por el publisher; no existe `SetFreeMode()` en runtime.

## Checklist operativo post-FASE 0

- [ ] Revocar certificados que estuvieron en git
- [ ] Reemitir par de firma de licencias
- [ ] Configurar `LicenseSigning_PfxPassword` en estaciones admin
- [ ] Verificar `.gitignore` bloquea `*.pfx`, `*.key`, claves TLS
