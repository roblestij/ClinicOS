# FASE 0 - TAREA 7: Certificates V2

## Objective

Validar:
- Thumbprints revocados
- Certificado V2
- Firma de licencias
- Validación de cadena

Entregable: Checklist completo.

---

## Certificate Architecture

### Certificate Types

1. **License Signing Certificate (V2)**
   - Purpose: Signs license .key files
   - Public certificate: `ClinicOS_LicenseSigning_V2.cer`
   - Thumbprint: `F26606BF05680D0C3E63BAE3305D283B24DBC76C`
   - Location: `certificates\` directory

2. **PostgreSQL TLS Certificate**
   - Purpose: SSL/TLS for PostgreSQL connections
   - Certificate: `server.crt`
   - Private key: `server.key`
   - Location: `Database\certificates\` directory

3. **Code Signing Certificate**
   - Purpose: Signs application executables
   - Status: Exposed in repository (revoked)
   - Thumbprint: In RevokedThumbprints list

---

## V2 Certificate Validation

### License Signing Certificate (V2)

**Current Thumbprint:** `F26606BF05680D0C3E63BAE3305D283B24DBC76C`

**Validation in LicenseService.cs:**
```csharp
private static X509Certificate2 LoadPublicCertificate()
{
    var configuredPath = Environment.GetEnvironmentVariable("SOFTWAREOS_LICENSE_CERT_PATH");
    var candidates = new[]
    {
        configuredPath,
        ClinicOsCertificatePaths.GetClientLicensePublicPath(),
        ClinicOsCertificatePaths.GetLicenseSigningPublicPath(),
        Path.Combine(AppContext.BaseDirectory, "certificates", ClinicOsCertificatePaths.LicenseSigningPublicFileName)
    };

    var path = candidates
        .Where(candidate => !string.IsNullOrWhiteSpace(candidate))
        .FirstOrDefault(File.Exists)
        ?? throw new FileNotFoundException(
            $"No se encontro el certificado publico de licencias ({ClinicOsCertificatePaths.LicenseSigningPublicFileName}). " +
            "Ejecute scripts/security/rotation/Invoke-FullCertificateRotation.ps1 en la estacion emisora.");

    var certificate = new X509Certificate2(path);
    var thumbprint = certificate.Thumbprint?.Replace(":", string.Empty, StringComparison.Ordinal);
    if (!string.IsNullOrWhiteSpace(thumbprint)
        && ClinicOsCertificatePaths.RevokedThumbprints.Contains(thumbprint))
    {
        certificate.Dispose();
        throw new CryptographicException(
            "El certificado publico de licencias esta revocado. Instale el certificado V2 emitido tras la rotacion.");
    }

    return certificate;
}
```

**Validation steps:**
1. Search for certificate in multiple locations
2. Load certificate file
3. Extract thumbprint
4. Check against RevokedThumbprints list
5. If revoked: throw CryptographicException
6. If valid: return certificate for signature verification

---

## Revoked Thumbprints

### RevokedThumbprints List

**Location:** `src\Infrastructure\Security\ClinicOsCertificatePaths.cs`

```csharp
public static readonly HashSet<string> RevokedThumbprints = new(StringComparer.OrdinalIgnoreCase)
{
    // ClinicOS_CodeSigning.pfx (expuesto en repositorio) — rellenar tras ejecutar Get-RevokedThumbprints.ps1
};
```

**Current state:** Empty (needs to be populated)

**Required action:** Execute `Get-RevokedThumbprints.ps1` to populate with actual revoked thumbprints

---

## Certificate Validation Checklist

### 1. V2 License Signing Certificate

**File:** `ClinicOS_LicenseSigning_V2.cer`

**Validation:**
- [ ] Certificate file exists in `certificates\` directory
- [ ] Certificate file is readable
- [ ] Certificate thumbprint: `F26606BF05680D0C3E63BAE3305D283B24DBC76C`
- [ ] Certificate is NOT in RevokedThumbprints list
- [ ] Certificate has valid expiration date
- [ ] Certificate has correct key usage (Digital Signature)
- [ ] Certificate is X.509 format
- [ ] Certificate can be loaded by X509Certificate2
- [ ] Certificate public key can be extracted
- [ ] Certificate can verify RSA signatures

**Verification command:**
```powershell
certutil -store MY F26606BF05680D0C3E63BAE3305D283B24DBC76C
```

---

### 2. Revoked Thumbprints List

**File:** `ClinicOsCertificatePaths.cs` (RevokedThumbprints)

**Validation:**
- [ ] RevokedThumbprints list is populated
- [ ] V1 certificate thumbprints are in list
- [ ] Exposed code signing certificate thumbprint is in list
- [ ] All thumbprints are SHA-1 format (no separators)
- [ ] Comparison is case-insensitive
- [ ] List is HashSet for O(1) lookup

**Required thumbprints to revoke:**
- [ ] V1 License Signing certificate thumbprint
- [ ] Exposed Code Signing certificate thumbprint
- [ ] Any other compromised certificates

**Verification:**
```powershell
# Execute script to get revoked thumbprints
.\scripts\security\rotation\Get-RevokedThumbprints.ps1
```

---

### 3. License Signature Verification

**Implementation:** `LicenseService.VerifySignature()`

**Validation:**
- [ ] License envelope has Signature field
- [ ] Signature is valid Base64
- [ ] Signature can be decoded
- [ ] Payload can be serialized to JSON
- [ ] Payload bytes can be hashed
- [ ] Signature bytes can be decoded
- [ ] V2 certificate public key can be extracted
- [ ] RSA public key can be obtained
- [ ] RSA.VerifyData() returns true
- [ ] Hash algorithm: SHA256
- [ ] Padding: PKCS1
- [ ] Signature verification succeeds for valid license
- [ ] Signature verification fails for invalid license
- [ ] Signature verification fails for V1-signed license

**Test cases:**
- [ ] Valid V2-signed license: verification succeeds
- [ ] Invalid signature: verification fails
- [ ] V1-signed license: verification fails (thumbprint revoked)
- [ ] Tampered payload: verification fails
- [ ] Corrupted signature: verification fails
- [ ] Missing signature: verification fails

---

### 4. PostgreSQL TLS Certificate

**Files:**
- `Database\certificates\server.crt`
- `Database\certificates\server.key`

**Validation:**
- [ ] server.crt exists in Database\certificates\
- [ ] server.key exists in Database\certificates\
- [ ] server.crt is readable by PostgreSQL process
- [ ] server.key is readable by PostgreSQL process
- [ ] server.crt matches server.key (pair validation)
- [ ] Certificate has valid expiration date
- [ ] Certificate is for localhost/127.0.0.1
- [ ] Certificate has correct key usage (Server Authentication)
- [ ] Private key is not password-protected (or password known)
- [ ] Certificate chain is valid (if CA-signed)
- [ ] PostgreSQL can load certificate
- [ ] PostgreSQL can load private key
- [ ] PostgreSQL SSL starts successfully
- [ ] Npgsql can connect with SSL

**Verification:**
```bash
# Test certificate
openssl x509 -in server.crt -text -noout

# Test key match
openssl x509 -noout -modulus -in server.crt | openssl md5
openssl rsa -noout -modulus -in server.key | openssl md5
# Both should match
```

---

### 5. Certificate Chain Validation

**For PostgreSQL TLS:**

**Validation:**
- [ ] If CA-signed: CA certificate is trusted
- [ ] If self-signed: Trust Server Certificate setting matches
- [ ] Certificate chain builds successfully
- [ ] No revoked certificates in chain
- [ ] No expired certificates in chain
- [ ] Certificate authority is recognized

**For License Signing:**

**Validation:**
- [ ] V2 certificate is self-signed or CA-signed
- [ ] If CA-signed: CA is trusted
- [ ] Certificate chain is not required (public key only)
- [ ] Thumbprint validation is primary check
- [ ] Revocation list check is primary check

---

### 6. Certificate Pinning

**PostgreSQL TLS:**

**Configuration:** `appsettings.json`
```json
"PostgreSQL": {
  "CertificateThumbprint": "F26606BF05680D0C3E63BAE3305D283B24DBC76C"
}
```

**Validation in MultiDbContextConfiguration.cs:**
```csharp
bool ValidateServerCertificate(System.Security.Cryptography.X509Certificates.X509Certificate? certificate, System.Net.Security.SslPolicyErrors sslPolicyErrors)
{
    if (sslPolicyErrors != System.Net.Security.SslPolicyErrors.None)
        return false;

    if (certificate == null || string.IsNullOrWhiteSpace(normalizedThumbprint))
        return false;

    var actualThumbprint = certificate.GetCertHashString()
        .Replace(":", string.Empty)
        .Replace(" ", string.Empty)
        .ToUpperInvariant();

    return string.Equals(actualThumbprint, normalizedThumbprint, StringComparison.OrdinalIgnoreCase);
}
```

**Validation:**
- [ ] Expected thumbprint configured in appsettings.json
- [ ] Thumbprint is normalized (no colons, no spaces, uppercase)
- [ ] Server certificate thumbprint matches expected
- [ ] SSL policy errors are None
- [ ] Certificate is not null
- [ ] Comparison is case-insensitive
- [ ] Pinning callback returns true for valid cert
- [ ] Pinning callback returns false for invalid cert
- [ ] Connection rejected if thumbprint mismatch

---

### 7. Certificate File Locations

**License Signing Certificate:**

**Search paths (in order):**
1. `SOFTWAREOS_LICENSE_CERT_PATH` environment variable
2. ProgramData path: `C:\ProgramData\SoftwareOS\ClinicOS\certificates\ClinicOS_LicenseSigning_V2.cer`
3. AppBase path: `{AppContext.BaseDirectory}\certificates\ClinicOS_LicenseSigning_V2.cer`

**Validation:**
- [ ] Certificate exists in at least one location
- [ ] First match is used
- [ ] Environment variable overrides other paths
- [ ] File is accessible
- [ ] File has correct permissions

**PostgreSQL TLS Certificates:**

**Location:** `Database\certificates\`

**Validation:**
- [ ] server.crt in `Database\certificates\`
- [ ] server.key in `Database\certificates\`
- [ ] Paths configured in PostgresProcessManager
- [ ] PostgreSQL process can access paths
- [ ] Files copied to output during build

---

### 8. Certificate Rotation

**Rotation script:** `scripts/security/rotation/Invoke-FullCertificateRotation.ps1`

**Validation:**
- [ ] Script exists
- [ ] Script can be executed
- [ ] Script generates new V2 certificate
- [ ] Script updates RevokedThumbprints list
- [ ] Script updates certificate files
- [ ] Script updates configuration
- [ ] Script backs up old certificates
- [ ] Script logs rotation actions

**Rotation checklist:**
- [ ] Generate new V2 certificate
- [ ] Revoke old V1 certificate thumbprint
- [ ] Update RevokedThumbprints in code
- [ ] Deploy new public certificate
- [ ] Re-sign all licenses with new certificate
- [ ] Update PostgreSQL TLS certificates
- [ ] Test signature verification
- [ ] Test TLS connections
- [ ] Verify old licenses are rejected
- [ ] Verify new licenses are accepted

---

## Certificate Security Checklist

### File Security
- [ ] Private keys are NOT in source control
- [ ] Private keys have restricted permissions
- [ ] Certificate files are not world-readable
- [ ] Certificate files are in secure directories
- [ ] Backup certificates are encrypted

### Operational Security
- [ ] Certificate expiration monitoring
- [ ] Certificate rotation schedule
- [ ] Revocation list maintenance
- [ ] Compromise response plan
- [ ] Certificate audit logging

### Validation Security
- [ ] Thumbprint validation (not just trust chain)
- [ ] Revocation list checked before trust
- [ ] Certificate pinning for TLS
- [ ] Signature verification for licenses
- [ ] No fallback to insecure validation

---

## Status

**TAREA 7 - Certificates V2:** DOCUMENTED
- ✅ Certificate architecture documented
- ✅ V2 certificate validation documented
- ✅ Revoked thumbprints documented
- ✅ 8 validation checklists created
- ✅ License signature verification documented
- ✅ PostgreSQL TLS certificate documented
- ✅ Certificate chain validation documented
- ✅ Certificate pinning documented
- ✅ Certificate file locations documented
- ✅ Certificate rotation documented
- ✅ Security checklist created
- ❌ **BLOCKED:** Cannot execute validation (runtime not functional)
- ⚠️ **ACTION REQUIRED:** Populate RevokedThumbprints list
- ⚠️ **ACTION REQUIRED:** Verify V2 certificate thumbprint

**Prerequisite:** Complete PostgreSQL binary population (see RUNTIME_BOOTSTRAP_FIX.md)

**Required actions:**
1. Execute `Get-RevokedThumbprints.ps1` to populate RevokedThumbprints
2. Verify V2 certificate thumbprint matches configuration
3. Validate certificate files exist in correct locations
4. Test signature verification with sample license
5. Test PostgreSQL TLS connection
6. Execute certificate rotation if needed

**Next steps:**
1. Populate PostgreSQL binaries
2. Execute certificate validation checklists
3. Populate RevokedThumbprints list
4. Verify all certificate validations pass
