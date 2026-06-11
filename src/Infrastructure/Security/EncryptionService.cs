using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using OS.Domain.Interfaces;

namespace OS.Infrastructure.Security;

/// <summary>
/// Servicio de encriptación AES-256-GCM (authenticated encryption) con claves derivadas
/// de Hardware ID usando PBKDF2-SHA256. Provee confidencialidad e integridad cumpliendo
/// HIPAA §164.312(a)(2)(iv) y §164.312(c)(1).
/// </summary>
[SupportedOSPlatform("windows")]
public class EncryptionService : IEncryptionService
{
    private readonly byte[] _key;
    private const int Pbkdf2Iterations = 600_000; // OWASP 2023 PBKDF2-SHA256 recommendation
    private const int KeySize = 32;   // 256 bits para AES-256
    private const int NonceSize = 12; // GCM standard nonce size
    private const int TagSize = 16;   // GCM authentication tag size

    /// <summary>
    /// Inicializa el servicio con una clave derivada del Hardware ID.
    /// </summary>
    /// <param name="hardwareId">Identificador hardware que sirve como semilla</param>
    public EncryptionService(HardwareId hardwareId)
    {
        _key = DeriveKeyFromHardwareInternal(hardwareId.CombinedHash);
    }

    /// <summary>
    /// Encripta texto plano usando AES-256 en modo CBC con PBKDF2.
    /// </summary>
    public string Encrypt(string plainText)
    {
        if (string.IsNullOrEmpty(plainText))
            throw new ArgumentException("El texto plano no puede estar vacío.", nameof(plainText));

        var plaintextBytes = Encoding.UTF8.GetBytes(plainText);
        var encryptedBytes = EncryptBytes(plaintextBytes);
        return Convert.ToBase64String(encryptedBytes);
    }

    /// <summary>
    /// Desencripta texto cifrado en Base64.
    /// </summary>
    public string Decrypt(string cipherText)
    {
        if (string.IsNullOrEmpty(cipherText))
            throw new ArgumentException("El texto cifrado no puede estar vacío.", nameof(cipherText));

        try
        {
            var cipherBytes = Convert.FromBase64String(cipherText);
            var plaintextBytes = DecryptBytes(cipherBytes);
            return Encoding.UTF8.GetString(plaintextBytes);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException("El texto cifrado no está en un formato Base64 válido.");
        }
    }

    /// <summary>
    /// Encripta bytes con AES-256-GCM (authenticated). Formato de salida: [nonce(12) | tag(16) | ciphertext].
    /// </summary>
    public byte[] EncryptBytes(byte[] data)
    {
        if (data == null || data.Length == 0)
            throw new ArgumentException("Los datos no pueden estar vacíos.", nameof(data));

        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var tag = new byte[TagSize];
        var ciphertext = new byte[data.Length];

        using var aesGcm = new AesGcm(_key, TagSize);
        aesGcm.Encrypt(nonce, data, ciphertext, tag);

        // Formato: nonce | tag | ciphertext
        var result = new byte[NonceSize + TagSize + ciphertext.Length];
        Buffer.BlockCopy(nonce, 0, result, 0, NonceSize);
        Buffer.BlockCopy(tag, 0, result, NonceSize, TagSize);
        Buffer.BlockCopy(ciphertext, 0, result, NonceSize + TagSize, ciphertext.Length);

        return result;
    }

    /// <summary>
    /// Desencripta bytes en formato [nonce(12) | tag(16) | ciphertext]. Verifica autenticidad.
    /// </summary>
    public byte[] DecryptBytes(byte[] data)
    {
        if (data == null || data.Length < NonceSize + TagSize)
            throw new ArgumentException("Los datos cifrados son inválidos o están incompletos.", nameof(data));

        var nonce = new byte[NonceSize];
        var tag = new byte[TagSize];
        var ciphertext = new byte[data.Length - NonceSize - TagSize];

        Buffer.BlockCopy(data, 0, nonce, 0, NonceSize);
        Buffer.BlockCopy(data, NonceSize, tag, 0, TagSize);
        Buffer.BlockCopy(data, NonceSize + TagSize, ciphertext, 0, ciphertext.Length);

        var plaintext = new byte[ciphertext.Length];
        using var aesGcm = new AesGcm(_key, TagSize);
        // Lanza CryptographicException si el tag no coincide (manipulacion detectada)
        aesGcm.Decrypt(nonce, ciphertext, tag, plaintext);

        return plaintext;
    }

    /// <summary>
    /// Deriva una clave de 256 bits (32 bytes) usando PBKDF2-SHA256 con 600,000 iteraciones (OWASP 2023).
    /// </summary>
    /// <param name="hardwareHash">Hash del Hardware ID que sirve como contraseña</param>
    /// <returns>Clave de 256 bits derivada</returns>
    public string DeriveKeyFromHardware(string hardwareHash)
    {
        var derivedKey = DeriveKeyFromHardwareInternal(hardwareHash);
        return Convert.ToHexString(derivedKey).ToLowerInvariant();
    }

    private static byte[] DeriveKeyFromHardwareInternal(string hardwareHash)
    {
        if (string.IsNullOrEmpty(hardwareHash))
            throw new ArgumentException("El hash de hardware no puede estar vacío.", nameof(hardwareHash));

        // Salt fijo pero único por aplicación
        var salt = Encoding.UTF8.GetBytes("ClinicOS_Offline_First_v1_2026");

        using var pbkdf2 = new Rfc2898DeriveBytes(
            hardwareHash,
            salt,
            Pbkdf2Iterations,
            HashAlgorithmName.SHA256);

        return pbkdf2.GetBytes(KeySize);
    }

    /// <summary>
    /// Obtiene la clave derivada en formato hexadecimal, lista para SQLCipher.
    /// </summary>
    public string GetDerivedKeyHex()
    {
        return Convert.ToHexString(_key);
    }
}
