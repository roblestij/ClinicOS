# FASE 0 — Checklist de validación

## Compilación

- [ ] `dotnet build src/Presentation/OS.Presentation.csproj -c ClinicOS_MX_Full_ES`
- [ ] `dotnet build src/Presentation/OS.Presentation.csproj -c ClinicOS_Demo_ES`
- [ ] `dotnet build src/Infrastructure/OS.Infrastructure.csproj -c Release`

## Seguridad

- [ ] No hay `*.pfx` ni contraseñas en código fuente
- [ ] `cert/ClinicOS_CodeSigning.pfx` eliminado del índice git (`Remove-CompromisedSecretsFromGitHistory.ps1`)
- [ ] Rotación V2 ejecutada (`Invoke-FullCertificateRotation.ps1 -AcceptRotationRisk`)
- [ ] `REVOKED-CERTIFICATE-THUMBPRINTS.json` poblado
- [ ] PAT Git rotado (remote con token expuesto)
- [ ] `DISTRIBUTION-HOLD.md` vigente hasta sign-off
- [ ] Certificados de firma de licencias revocados y reemitidos
- [ ] `LicenseSigning_PfxPassword` configurado vía DPAPI en estación emisora
- [ ] Importación de `.key` exige NIP en `LicensePinDialog`
- [ ] `LicenseValidationInterceptor` activo en los 3 DbContext

## Runtime

- [ ] Arranque sin licencia → solicita importación + NIP
- [ ] Licencia válida + NIP → escritura en pacientes/productos
- [ ] Licencia expirada / solo lectura → `SaveChanges` bloqueado por interceptor
- [ ] Build Demo: semilla solo después de licencia válida

## Tests

- [ ] Tests de licencia real: variables `CLINICOS_TEST_LICENSE_PFX_PATH` / `PASSWORD`
- [ ] `dotnet test` (proyecto OS.Tests — resolver CS0579 duplicados si aplica)
