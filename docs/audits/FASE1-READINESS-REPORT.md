# FASE 1 Readiness Report

## Executive Summary

- **Phase:** FASE 1
- **Result:** **READY_FOR_PHASE_1**
- **Rationale:** The ClinicOS codebase already supports automatic embedded PostgreSQL startup and local license activation. The remaining operational dependencies are external TLS provisioning, .NET runtime installation, and local data/backup procedures.

## 1. Risks abiertos

- TLS provisioning is required before startup.
  - Evidence: `src/Infrastructure/Data/PostgresProcessManager.cs` throws if `ClinicOS_PostgresTls_V2.crt` or `ClinicOS_PostgresTls_V2.key` are missing.
- Runtime dependency on .NET 8.
  - Evidence: `OS.Presentation.runtimeconfig.json` is present in the publish output, indicating a framework-dependent deployment expectation.
- Local filesystem permissions.
  - Evidence: `PostgresStartupHealthCheck.CheckAsync()` handles `UnauthorizedAccessException` and can fail if the process cannot access `Database/bin` or the secrets directory.

## 2. Dependencias operacionales

- `Database/bin` PostgreSQL runtime files must be present next to `OS.Presentation.exe`.
- TLS secrets directory must exist and contain both certificate and key.
- Local user must have write access to `%LocalAppData%\SoftwareOS\ClinicOS\pg_data`.
- The target machine must have the .NET 8 runtime installed if the package is not self-contained.

## 3. Dependencias de despliegue

- Release package containing:
  - `OS.Presentation.exe`
  - `OS.Presentation.runtimeconfig.json`
  - `appsettings.json`
  - `Database\bin\postgres.exe`
  - `Database\bin\initdb.exe`
  - `Database\bin\pg_isready.exe`
- Application install folder must preserve the published `Database` tree structure.

## 4. Dependencias de certificados

- `ClinicOS_PostgresTls_V2.crt`
- `ClinicOS_PostgresTls_V2.key`
- Default location:
  - `%ProgramData%\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2`
- Override via:
  - `CLINICOS_POSTGRES_TLS_DIR`

Evidence:
- `src/Infrastructure/InfrastructureServiceExtensions.cs` resolves the certificate directory from `CLINICOS_POSTGRES_TLS_DIR` or `ClinicOsCertificatePaths.GetPostgresTlsDirectory()`.
- `src/Infrastructure/Security/ClinicOsCertificatePaths.cs` defines the default secret path and file names.

## 5. Dependencias de backup

- Backup the PostgreSQL data directory:
  - `%LocalAppData%\SoftwareOS\ClinicOS\pg_data`
- Backup TLS secrets:
  - `%ProgramData%\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2`
- Backup license key files separately.

## 6. Dependencias de recuperación

- Restore TLS certificates from backup if missing or corrupt.
- Restore the local PostgreSQL data directory from backup if the cluster is damaged.
- Redeploy the release package if `Database/bin` is missing.
- Re-import the license if the original license key is lost.

## 7. Can ClinicOS start PostgreSQL automatically?

### Answer: Yes.

ClinicOS can start PostgreSQL automatically if the operational prerequisites are met.

Evidence:

- `src/Presentation/UI/Views/SplashWindow.xaml.cs`
  - `LoadSystemAsync()` calls `PostgresStartupHealthCheck.CheckAsync()` before showing the main UI.
- `src/Infrastructure/Health/PostgresStartupHealthCheck.cs`
  - Invokes `PostgresProcessManager.StartAsync()` and waits for `pg_isready.exe` readiness.
- `src/Infrastructure/Data/PostgresProcessManager.cs`
  - Automatically initializes the local cluster with `initdb.exe` when `%LocalAppData%\SoftwareOS\ClinicOS\pg_data\PG_VERSION` is missing.
  - Uses `Database/bin` executables to start PostgreSQL.
  - Resolves TLS material from the configured secrets path.

No missing code dependency was detected for automatic startup. The primary startup dependency is external TLS provisioning.

## 8. Conclusion

- **Status:** `READY_FOR_PHASE_1`
- **Conditional note:** This readiness is contingent on operational execution of TLS provisioning, local directory permissions, `.NET 8` runtime availability, and backup/recovery procedures.

## 9. Recommended next steps

1. Implement the TLS provisioning process documented in `docs/operations/POSTGRES-TLS-PROVISIONING.md`.
2. Validate a clean install using `docs/operations/FIRST-INSTALL-REQUIREMENTS.md`.
3. Use the deployment checklist in `docs/operations/DEPLOYMENT-CHECKLIST.md` for rollout.
4. Maintain regular backups of `%LocalAppData%\SoftwareOS\ClinicOS\pg_data` and the TLS secrets store.
