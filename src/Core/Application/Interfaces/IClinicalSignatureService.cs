namespace OS.Application.Interfaces;

/// <summary>
/// Resultado de una firma electronica de documento clinico.
/// </summary>
public sealed class ClinicalSignatureResult
{
    public string DocumentHash { get; init; } = string.Empty;
    public string Signature { get; init; } = string.Empty;
    public string SignerUserId { get; init; } = string.Empty;
    public string SignerCertificateThumbprint { get; init; } = string.Empty;
    public DateTime SignedAtUtc { get; init; }
    public string Algorithm { get; init; } = "SHA256-RSA-PKCS1";
}

/// <summary>
/// Servicio de firma electronica para documentos clinicos.
/// Cumple NOM-024-SSA3-2012 §6.5 (firma electronica avanzada) y HIPAA §164.312(c)(1) (integridad).
/// Para Mexico es compatible con flujos de e.firma SAT (RSA-2048 + SHA-256).
/// </summary>
public interface IClinicalSignatureService
{
    /// <summary>
    /// Firma digitalmente un documento clinico generando hash SHA-256 + firma RSA del firmante.
    /// </summary>
    /// <param name="documentContent">Contenido del documento clinico (PDF/JSON/HL7).</param>
    /// <param name="signerUserId">Identificador del medico/usuario firmante.</param>
    /// <param name="signerCertificate">Certificado X.509 con clave privada (PFX o e.firma SAT).</param>
    /// <param name="certificatePassword">Password del PFX/e.firma.</param>
    Task<ClinicalSignatureResult> SignDocumentAsync(
        byte[] documentContent,
        string signerUserId,
        byte[] signerCertificate,
        string certificatePassword);

    /// <summary>
    /// Verifica la firma de un documento clinico.
    /// </summary>
    /// <param name="documentContent">Documento original.</param>
    /// <param name="signature">Firma en Base64.</param>
    /// <param name="signerCertificatePublicKey">Clave publica del firmante (formato CER).</param>
    Task<bool> VerifySignatureAsync(
        byte[] documentContent,
        string signature,
        byte[] signerCertificatePublicKey);

    /// <summary>
    /// Calcula solo el hash SHA-256 de un documento clinico (sin firma RSA).
    /// Util para audit chains y firma diferida.
    /// </summary>
    string ComputeDocumentHash(byte[] documentContent);
}
