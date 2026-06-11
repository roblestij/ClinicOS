namespace OS.Infrastructure.Security;

/// <summary>
/// Rutas y nombres de certificados V2 (post-rotación). Material privado NUNCA en repositorio.
/// Separación: license signing | code signing | PostgreSQL TLS.
/// </summary>
public static class ClinicOsCertificatePaths
{
    public const string SecretsRootFolder = "Secrets";
    public const string LicenseSigningFolder = "license-signing-v2";
    public const string CodeSigningFolder = "code-signing-v2";
    public const string PostgresTlsFolder = "postgres-tls-v2";

    public const string LicenseSigningPublicFileName = "ClinicOS_LicenseSigning_V2.cer";
    public const string LicenseSigningPrivateFileName = "ClinicOS_LicenseSigning_V2.pfx";
    public const string CodeSigningPrivateFileName = "ClinicOS_CodeSigning_V2.pfx";
    public const string PostgresTlsCertificateFileName = "ClinicOS_PostgresTls_V2.crt";
    public const string PostgresTlsPrivateKeyFileName = "ClinicOS_PostgresTls_V2.key";

    /// <summary>Certificados revocados que no deben reutilizarse (thumbprints SHA1 sin separadores).</summary>
    public static readonly HashSet<string> RevokedThumbprints = new(StringComparer.OrdinalIgnoreCase)
    {
        // ClinicOS_CodeSigning.pfx (expuesto en repositorio) — rellenar tras ejecutar Get-RevokedThumbprints.ps1
    };

    public static string GetProgramDataRoot() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "SoftwareOS",
            "ClinicOS");

    public static string GetSecretsRoot() =>
        Path.Combine(GetProgramDataRoot(), SecretsRootFolder);

    public static string GetLicenseSigningDirectory() =>
        Path.Combine(GetSecretsRoot(), LicenseSigningFolder);

    public static string GetLicenseSigningPublicPath() =>
        Path.Combine(GetLicenseSigningDirectory(), LicenseSigningPublicFileName);

    public static string GetLicenseSigningPrivatePath() =>
        Path.Combine(GetLicenseSigningDirectory(), LicenseSigningPrivateFileName);

    public static string GetClientLicenseCertsDirectory() =>
        Path.Combine(GetProgramDataRoot(), "Licensing", "certs");

    public static string GetClientLicensePublicPath() =>
        Path.Combine(GetClientLicenseCertsDirectory(), LicenseSigningPublicFileName);

    public static string GetCodeSigningPrivatePath() =>
        Path.Combine(GetSecretsRoot(), CodeSigningFolder, CodeSigningPrivateFileName);

    public static string GetPostgresTlsDirectory() =>
        Path.Combine(GetSecretsRoot(), PostgresTlsFolder);
}
