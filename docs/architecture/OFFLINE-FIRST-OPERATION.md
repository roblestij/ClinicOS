# Offline-First Operation

## Purpose

This document describes the ClinicOS architecture for offline-first operation and recovery.

## Local-only operation

ClinicOS embeds PostgreSQL and does not require a cloud database service to start.

Key local dependencies:

- `src/Infrastructure/Data/PostgresProcessManager.cs` manages embedded PostgreSQL startup
- `src/Infrastructure/Health/PostgresStartupHealthCheck.cs` validates local DB readiness
- `src/Presentation/UI/Views/SplashWindow.xaml.cs` executes the startup health check before showing the main UI

The embedded database runs entirely on `127.0.0.1` and uses local files for data storage.

## Operation when isolated

When the machine has no network connectivity, ClinicOS can still operate because:

- PostgreSQL runs locally from `Database\bin`
- Application data is stored locally under `%LocalAppData%\SoftwareOS\ClinicOS\pg_data`
- License validation is local and based on stored key and HWID
- No cloud-based license activation or remote database access is required for startup

## Operation on LAN

ClinicOS is designed to function in a local environment.

- The embedded database is not dependent on external cloud services.
- LAN connectivity is not required for core application startup.
- If LAN resources exist, they are separate from the embedded PostgreSQL bootstrap path.

## Local dependencies

The application relies on the following local artifacts:

- `Database\bin\postgres.exe`, `initdb.exe`, `pg_isready.exe`
- `appsettings.json` and application binaries
- TLS secrets directory for PostgreSQL encryption
- Local data directory under `%LocalAppData%\SoftwareOS\ClinicOS\pg_data`
- Windows .NET runtime support

## Absence of cloud dependencies

ClinicOS startup does not require:

- external cloud DB services
- external license verification servers
- network-based database startup or remote storage

All critical runtime dependencies are packaged with the release output or provisioned locally.

## Network loss recovery

If network connectivity is lost during operation:

- the embedded PostgreSQL instance remains available locally
- local read/write operations continue against the local `pg_data` cluster
- no cloud fallback is required for the application to remain functional

## Unexpected restart recovery

ClinicOS recovers from unexpected restarts by reusing the existing PostgreSQL cluster if it is intact.

- `PostgresProcessManager` checks for `PG_VERSION` in the data directory
- if present, it does not rerun `initdb`
- if missing, it initializes a new cluster automatically

### Recovery considerations

- If local data is corrupted, restore from a backup of `%LocalAppData%\SoftwareOS\ClinicOS\pg_data`
- Ensure TLS secrets are present on restart
- The embedded database startup is deterministic and local, so the main recovery dependency is file system state

## Summary

ClinicOS is architected for offline-first operation. Its startup path is local, and the embedded PostgreSQL bootstrap is self-contained once TLS and runtime binaries are available.
