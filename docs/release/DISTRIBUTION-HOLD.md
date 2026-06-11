# ⛔ DISTRIBUCIÓN PÚBLICA SUSPENDIDA

**Estado:** ROTACIÓN DE CERTIFICADOS EN CURSO  
**Autoridad:** Documento Maestro de Transformación — FASE 0

No publique instaladores, actualizaciones ni artefactos firmados con material criptográfico anterior a la rotación V2.

## Requisitos para levantar el hold

1. Ejecutar rotación completa: `scripts/security/rotation/Invoke-FullCertificateRotation.ps1`
2. Purgar historial git: `scripts/security/rotation/Remove-CompromisedSecretsFromGitHistory.ps1`
3. Revocar thumbprints comprometidos (ver `docs/security/REVOKED-CERTIFICATE-THUMBPRINTS.json`)
4. Validar checklist: `docs/security/FASE0-VALIDATION-CHECKLIST.md`
5. Aprobación explícita de seguridad / arquitectura

## Material prohibido en releases

- `cert/ClinicOS_CodeSigning.pfx` (revocado)
- `SoftwareOS_Compliance.cer` / `.pfx` (cadena anterior)
- Contraseñas `P@ssw0rd!`, `SecureP@ssw0rd!2024` o cualquier secreto del repositorio histórico
