# PostgreSQL TLS Provisioning

## Purpose

This document describes how to provision PostgreSQL TLS certificates for ClinicOS embedded database startup.

## Required files

ClinicOS expects the following files for embedded PostgreSQL TLS:

- `ClinicOS_PostgresTls_V2.crt`
- `ClinicOS_PostgresTls_V2.key`

These files must be available to ClinicOS before it attempts to start the embedded PostgreSQL server.

## Supported locations

ClinicOS resolves PostgreSQL TLS material from one of two sources:

1. Environment variable:
   - `CLINICOS_POSTGRES_TLS_DIR`
   - When defined, ClinicOS uses this path for both certificate and private key.

2. Default secrets directory:
   - `%ProgramData%\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2`

The default location is derived from `OS.Infrastructure.Security.ClinicOsCertificatePaths.GetPostgresTlsDirectory()`.

## Directory structure

The expected directory layout is:

```
%ProgramData%\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2\
    ClinicOS_PostgresTls_V2.crt
    ClinicOS_PostgresTls_V2.key
```

If `CLINICOS_POSTGRES_TLS_DIR` is set, the directory structure is equivalent, but the root path may differ.

## Validation of existence

ClinicOS validates TLS provisioning during PostgreSQL startup in `src/Infrastructure/Data/PostgresProcessManager.cs`.

The following checks are performed before startup:

- `Directory.Exists(<tls-dir>)`
- `File.Exists(<tls-dir>\ClinicOS_PostgresTls_V2.crt)`
- `File.Exists(<tls-dir>\ClinicOS_PostgresTls_V2.key)`

If either file is missing, the bootstrap fails with a `FileNotFoundException` and ClinicOS cannot continue.

## Validation of permissions

The runtime process must be able to read both TLS files.

ClinicOS does not explicitly validate ACLs beyond file existence, but it does catch `UnauthorizedAccessException` during startup in `PostgresStartupHealthCheck.CheckAsync()`.

For Windows deployments:

- Ensure the local user account running ClinicOS has read access to `%ProgramData%\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2`.
- Do not place the private key in a repository or public location.
- Keep the `.key` file protected and accessible only to the application service account.

## Provisioning procedure

1. Create the directory:
   - `%ProgramData%\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2`
2. Place the TLS material in that directory:
   - `ClinicOS_PostgresTls_V2.crt`
   - `ClinicOS_PostgresTls_V2.key`
3. If using a custom path, set `CLINICOS_POSTGRES_TLS_DIR` to that directory before launching ClinicOS.
4. Start ClinicOS and verify that `PostgresStartupHealthCheck` succeeds.

## Recovery procedure

If TLS files are lost or corrupted:

1. Stop ClinicOS completely.
2. Restore the following from a secure backup:
   - `%ProgramData%\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2\ClinicOS_PostgresTls_V2.crt`
   - `%ProgramData%\SoftwareOS\ClinicOS\Secrets\postgres-tls-v2\ClinicOS_PostgresTls_V2.key`
3. Ensure the files are readable by the ClinicOS runtime user.
4. Restart ClinicOS.

If recovery from backup is not possible, regenerate TLS material externally as described in the rotation procedure.

## Rotation procedure

ClinicOS includes rotation scripts under `scripts/security/rotation`.

The relevant scripts are:

- `scripts/security/rotation/New-ClinicOsPostgresTlsCertificate.ps1`
- `scripts/security/rotation/Invoke-FullCertificateRotation.ps1`
- `scripts/security/rotation/_CertificateRotationCommon.ps1`

Rotation steps:

1. Run `New-ClinicOsPostgresTlsCertificate.ps1` on a secure machine.
2. Confirm the generated files appear in the configured secrets directory.
3. Replace the existing `ClinicOS_PostgresTls_V2.crt` and `ClinicOS_PostgresTls_V2.key` atomically.
4. Restart ClinicOS.

### Important

- TLS private keys must remain outside the source repository.
- TLS provisioning is a deployment-time operational dependency, not a code dependency.
