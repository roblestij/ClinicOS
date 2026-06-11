using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Serilog;

namespace OS.Infrastructure.Security;

/// <summary>
/// Proveedor de seguridad de licencias que carga y valida la clave pública RSA-4096.
/// </summary>
public sealed class LicenseSecurityProvider : IDisposable
{
    private readonly RSA _publicKey;
    private readonly ILogger _logger;
    private bool _disposed;

    public LicenseSecurityProvider(ILogger logger)
    {
        _logger = logger;
        _publicKey = LoadPublicKeyFromResource();
    }

    /// <summary>
    /// Carga la clave pública desde recurso incrustado.
    /// </summary>
    private RSA LoadPublicKeyFromResource()
    {
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            const string resourceName = "OS.Infrastructure.Resources.public_key.pem";

            using (var stream = assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                {
                    _logger.Error("No se encontró el recurso incrustado: {ResourceName}", resourceName);
                    throw new FileNotFoundException($"Recurso de clave pública no encontrado: {resourceName}");
                }

                using (var reader = new StreamReader(stream, Encoding.UTF8))
                {
                    var pemContent = reader.ReadToEnd();
                    return LoadPublicKeyFromPem(pemContent);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error al cargar la clave pública desde recurso");
            throw;
        }
    }

    /// <summary>
    /// Carga una clave pública RSA desde formato PEM.
    /// </summary>
    private RSA LoadPublicKeyFromPem(string pemContent)
    {
        try
        {
            var rsa = RSA.Create();

            // Remover encabezado y pie PEM, y saltos de línea
            var keyData = pemContent
                .Replace("-----BEGIN PUBLIC KEY-----", "")
                .Replace("-----END PUBLIC KEY-----", "")
                .Replace("\r", "")
                .Replace("\n", "")
                .Trim();

            var keyBytes = Convert.FromBase64String(keyData);
            rsa.ImportSubjectPublicKeyInfo(keyBytes, out _);

            _logger.Information("Clave pública RSA-4096 cargada exitosamente");
            return rsa;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error al importar clave pública desde PEM");
            throw;
        }
    }

    /// <summary>
    /// Verifica la firma digital de datos usando RSA-4096 con SHA256.
    /// </summary>
    public bool VerifySignature(byte[] data, byte[] signature)
    {
        try
        {
            return _publicKey.VerifyData(
                data,
                signature,
                HashAlgorithmName.SHA256,
                RSASignaturePadding.Pkcs1
            );
        }
        catch (Exception ex)
        {
            _logger.Warning(ex, "Error al verificar firma digital");
            return false;
        }
    }

    /// <summary>
    /// Verifica la firma digital de un string UTF-8.
    /// </summary>
    public bool VerifySignature(string data, byte[] signature)
    {
        var dataBytes = Encoding.UTF8.GetBytes(data);
        return VerifySignature(dataBytes, signature);
    }

    /// <summary>
    /// Verifica la firma digital en formato hexadecimal.
    /// </summary>
    public bool VerifySignatureFromHex(string data, string signatureHex)
    {
        try
        {
            var signature = Convert.FromHexString(signatureHex);
            return VerifySignature(data, signature);
        }
        catch (Exception ex)
        {
            _logger.Warning(ex, "Error al verificar firma en formato hexadecimal");
            return false;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;

        _publicKey?.Dispose();
        _disposed = true;
    }
}
