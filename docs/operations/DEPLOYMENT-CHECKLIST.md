# Deployment Checklist

## PRE-INSTALL

- [ ] Verify target machine is Windows and supports .NET 8.
- [ ] Confirm `.NET 8 Windows Desktop runtime` is installed if the package is framework-dependent.
- [ ] Confirm the release package includes:
  - `OS.Presentation.exe`
  - `OS.Presentation.runtimeconfig.json`
  - `appsettings.json`
  - `Database\bin\postgres.exe`
  - `Database\bin\initdb.exe`
  - `Database\bin\pg_isready.exe`
- [ ] Prepare TLS secrets:
  - `ClinicOS_PostgresTls_V2.crt`
  - `ClinicOS_PostgresTls_V2.key`
- [ ] Decide TLS location:
  - default: `%ProgramData%\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2`
  - or alternate: set `CLINICOS_POSTGRES_TLS_DIR`
- [ ] Ensure deployment user has write access to `%LocalAppData%\SoftwareOS\ClinicOS`

## INSTALL

- [ ] Deploy the application package to the target folder.
- [ ] Copy TLS secrets to the configured directory.
- [ ] Verify `Database\bin` is located next to `OS.Presentation.exe`.
- [ ] Confirm `appsettings.json` is present and contains expected runtime values.
- [ ] If using a custom TLS path, set `CLINICOS_POSTGRES_TLS_DIR` in the environment.
- [ ] Ensure the `Database\bin` directory is not blocked by Windows SmartScreen or antivirus.

## POST-INSTALL

- [ ] Start ClinicOS once to trigger embedded PostgreSQL startup.
- [ ] Verify no error dialog appears regarding PostgreSQL startup.
- [ ] Confirm `%LocalAppData%\SoftwareOS\ClinicOS\pg_data` has been created.
- [ ] Verify TLS files are accessible to the ClinicOS process.
- [ ] Confirm the local PostgreSQL cluster created by `initdb.exe` is present if this is the first run.

## VALIDATION

- [ ] Confirm `PostgresStartupHealthCheck` completed successfully.
- [ ] Confirm ClinicOS shows the main UI after splash initialization.
- [ ] Confirm a license is imported and write-permission is enabled if required.
- [ ] Check application logs for successful PostgreSQL startup and absence of certificate errors.
- [ ] If startup fails, review the following:
  - `Database\bin` exists and contains `postgres.exe`
  - TLS files exist in the configured directory
  - `%LocalAppData%\SoftwareOS\ClinicOS\pg_data` is writable
  - Windows permissions allow ClinicOS to access the secrets and data directories

## BACKUP

- [ ] Backup `%LocalAppData%\SoftwareOS\ClinicOS\pg_data` regularly.
- [ ] Backup TLS secrets from `%ProgramData%\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2`.
- [ ] Backup license files and activation information separately.
- [ ] Store backups in a secure, offline-safe location.

## RECOVERY

- [ ] If PostgreSQL fails to start, restore `pg_data` from the most recent backup.
- [ ] If TLS material is missing or corrupted, restore `ClinicOS_PostgresTls_V2.crt` and `ClinicOS_PostgresTls_V2.key`.
- [ ] If `Database\bin` is missing, redeploy the release package.
- [ ] After recovery actions, restart ClinicOS and verify `PostgresStartupHealthCheck` success.
- [ ] If recovery requires reinitialization, ensure a licensed clinic data backup exists before deleting `pg_data`.
