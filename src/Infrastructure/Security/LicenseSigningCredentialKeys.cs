namespace OS.Infrastructure.Security;

/// <summary>
/// Claves para credenciales DPAPI de firma de licencias (estación emisora / admin).
/// Separado de code-signing y de TLS PostgreSQL (Documento Maestro FASE 0).
/// </summary>
public static class LicenseSigningCredentialKeys
{
    public const string PfxPassword = "LicenseSigning_PfxPassword";
}
