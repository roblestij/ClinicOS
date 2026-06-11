# First Install Requirements

## Purpose

This document describes the minimum operational requirements for a clean ClinicOS installation.

## Required components

### 1. Release package contents

ClinicOS requires the following files and folders in the release package:

- `OS.Presentation.exe`
- `OS.Presentation.runtimeconfig.json`
- `appsettings.json`
- `Database\bin\` containing PostgreSQL executables:
  - `postgres.exe`
  - `initdb.exe`
  - `pg_isready.exe`
  - plus the standard PostgreSQL support executables
- `Database\LatoFont\` and other application assets as included in the published package

### 2. Runtime platform

ClinicOS is built on .NET 8 and requires the appropriate Windows runtime:

- .NET 8 Windows Desktop runtime

If the package is published as framework-dependent, the target machine must have the runtime installed.

### 3. PostgreSQL requirements

The embedded PostgreSQL bootstrap path requires:

- `Database\bin` present next to the ClinicOS executable
- Writable local data directory:
  - `%LocalAppData%\SoftwareOS\ClinicOS\pg_data`
- Read/write permissions for the current local user on the `pg_data` path
- TLS certificate material provided before first startup

### 4. TLS certificates

For real production startup, ClinicOS requires:

- `ClinicOS_PostgresTls_V2.crt`
- `ClinicOS_PostgresTls_V2.key`

Place them in either:

- `%ProgramData%\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2`

or set the environment variable:

- `CLINICOS_POSTGRES_TLS_DIR`

If the TLS files are missing, the embedded PostgreSQL bootstrap will fail with a missing certificate error.

### 5. License file

ClinicOS requires a valid license key for write-enabled operation.

- License import occurs through the UI during startup.
- The app supports `*.key` license files.
- Hardware ID is shown to the user and used to generate device-specific licenses.

## Required directories

ClinicOS startup relies on the following locations:

- Application install folder containing `OS.Presentation.exe`
- `%LocalAppData%\SoftwareOS\ClinicOS\pg_data` for PostgreSQL data
- `%ProgramData%\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2` for TLS secrets (or custom path via env var)

## Minimal configuration

The minimum configuration for a clean installation is:

- Release package deployed to a writable folder
- .NET 8 runtime installed or self-contained package
- `Database\bin` present with PostgreSQL runtime files
- TLS secrets directory or `CLINICOS_POSTGRES_TLS_DIR` configured
- Local Windows user able to access `%LocalAppData%\SoftwareOS\ClinicOS`
- `appsettings.json` present and valid
- Valid license file available for first activation

## Runtime initialization behavior

On first run, ClinicOS will attempt to bootstrap PostgreSQL automatically using `src/Infrastructure/Data/PostgresProcessManager.cs`.

If `%LocalAppData%\SoftwareOS\ClinicOS\pg_data\PG_VERSION` is missing, ClinicOS will run `initdb.exe` to initialize the local PostgreSQL cluster.

If the cluster exists, the process will reuse it rather than recreate it.

## Notes

- The environment variable `CLINICOS_ALLOW_FAKE_POSTGRES=1` is for test simulation only and should not be used in production.
- TLS certificate provisioning is an operational dependency required before the first startup.
