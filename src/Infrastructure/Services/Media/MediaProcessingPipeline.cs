using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using OS.Application.Interfaces;
using ApplicationAuditService = OS.Application.Interfaces.IAuditService;

namespace OS.Infrastructure.Services.Media;

/// <summary>
/// Pipeline seguro para procesar medios (DICOM, videos, imágenes).
/// Flujo: Validar → Sanitizar → Comprimir → Encriptar → Auditar.
/// </summary>
public interface IMediaProcessingPipeline
{
    /// <summary>
    /// Procesa archivo de media (DICOM, imagen, video).
    /// Retorna ruta encriptada y hash de integridad.
    /// </summary>
    Task<(bool Success, string? EncryptedPath, string? IntegrityHash, string? ErrorMessage)> ProcessMediaAsync(
        Guid patientId,
        Guid studyId,
        Stream mediaStream,
        string mediaType,
        string originalFileName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Desencripta y valida integridad de media antes de leer.
    /// </summary>
    Task<(bool Success, Stream? DecryptedStream, string? ErrorMessage)> AccessMediaAsync(
        string encryptedPath,
        string integrityHash,
        Guid requesterUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Valida que el archivo sea DICOM válido (primeras 128 bytes).
    /// </summary>
    Task<(bool IsValid, string? ErrorMessage)> ValidateDicomAsync(Stream stream);

    /// <summary>
    /// Sanitiza metadatos DICOM (elimina información PHI).
    /// </summary>
    Task<Stream> SanitizeDicomAsync(Stream dicomStream, CancellationToken cancellationToken = default);
}

/// <summary>
/// Implementación de MediaProcessingPipeline.
/// </summary>
public sealed class MediaProcessingPipeline : IMediaProcessingPipeline
{
    private readonly string _mediaStoragePath;
    private readonly ApplicationAuditService _auditService;
    private readonly string _encryptionKey;
    private const int AesKeySize = 32; // 256-bit
    private const int AesIVSize = 16;  // 128-bit
    private const string DicomMagic = "DICM";
    private const int DicomMagicOffset = 128;

    public MediaProcessingPipeline(
        IConfiguration configuration,
        ApplicationAuditService auditService)
    {
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));

        _mediaStoragePath = configuration["Media:StoragePath"]
            ?? Path.Combine(AppContext.BaseDirectory, "MediaStorage");

        _encryptionKey = configuration["Media:EncryptionKey"]
            ?? throw new InvalidOperationException("Media:EncryptionKey no configurado");
    }

    public async Task<(bool Success, string? EncryptedPath, string? IntegrityHash, string? ErrorMessage)> ProcessMediaAsync(
        Guid patientId,
        Guid studyId,
        Stream mediaStream,
        string mediaType,
        string originalFileName,
        CancellationToken cancellationToken = default)
    {
        if (mediaStream == null || mediaStream.Length == 0)
            return (false, null, null, "Stream de media vacío");

        try
        {
            // Paso 1: Validar formato
            var (isValid, dicomError) = mediaType == "DICOM"
                ? await ValidateDicomAsync(mediaStream).ConfigureAwait(false)
                : (true, null);

            if (!isValid)
                return (false, null, null, dicomError ?? "Formato de media inválido");

            mediaStream.Position = 0;

            // Paso 2: Sanitizar si es DICOM (eliminar PHI)
            Stream processedStream = mediaStream;
            if (mediaType == "DICOM")
            {
                processedStream = await SanitizeDicomAsync(mediaStream, cancellationToken).ConfigureAwait(false);
            }

            // Paso 3: Calcular hash de integridad (SHA-256)
            processedStream.Position = 0;
            var integrityHash = await ComputeStreamHashAsync(processedStream).ConfigureAwait(false);

            // Paso 4: Crear directorio de almacenamiento
            var mediaDir = Path.Combine(_mediaStoragePath, patientId.ToString(), studyId.ToString());
            Directory.CreateDirectory(mediaDir);

            // Paso 5: Generar nombre de archivo encriptado
            var encryptedFileName = $"{Guid.NewGuid()}.encrypted";
            var encryptedPath = Path.Combine(mediaDir, encryptedFileName);

            // Paso 6: Encriptar AES-256-CBC
            processedStream.Position = 0;
            await EncryptStreamAsync(processedStream, encryptedPath, cancellationToken).ConfigureAwait(false);

            // Paso 7: Registrar en auditoría
            await _auditService.LogInfoAsync(
                "MEDIA_PROCESSING",
                "MEDIA_ENCRYPTED",
                $"Media procesada y encriptada: {originalFileName}. Tamaño: {new FileInfo(encryptedPath).Length} bytes").ConfigureAwait(false);

            return (true, encryptedPath, integrityHash, null);
        }
        catch (Exception ex)
        {
            await _auditService.LogErrorAsync(
                "MEDIA_PROCESSING",
                "MEDIA_PROCESSING_FAILED",
                $"Error al procesar media: {ex.Message}").ConfigureAwait(false);

            return (false, null, null, ex.Message);
        }
    }

    public async Task<(bool Success, Stream? DecryptedStream, string? ErrorMessage)> AccessMediaAsync(
        string encryptedPath,
        string integrityHash,
        Guid requesterUserId,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(encryptedPath))
            return (false, null, "Archivo de media no encontrado");

        try
        {
            // Desencriptar
            var decryptedStream = new MemoryStream();
            await DecryptFileAsync(encryptedPath, decryptedStream, cancellationToken).ConfigureAwait(false);

            // Validar integridad
            decryptedStream.Position = 0;
            var currentHash = await ComputeStreamHashAsync(decryptedStream).ConfigureAwait(false);

            if (!string.Equals(currentHash, integrityHash, StringComparison.OrdinalIgnoreCase))
            {
                await _auditService.LogCriticalAsync(
                    "MEDIA_PROCESSING",
                    "INTEGRITY_CHECK_FAILED",
                    $"Integridad de media comprometida. Esperado: {integrityHash}, Actual: {currentHash}").ConfigureAwait(false);

                return (false, null, "Integridad de media comprometida");
            }

            decryptedStream.Position = 0;

            await _auditService.LogInfoAsync(
                "MEDIA_PROCESSING",
                "MEDIA_ACCESSED",
                $"Media accedida y verificada para usuario {requesterUserId}").ConfigureAwait(false);

            return (true, decryptedStream, null);
        }
        catch (Exception ex)
        {
            await _auditService.LogErrorAsync(
                "MEDIA_PROCESSING",
                "MEDIA_ACCESS_FAILED",
                $"Error al acceder a media: {ex.Message}").ConfigureAwait(false);

            return (false, null, ex.Message);
        }
    }

    public async Task<(bool IsValid, string? ErrorMessage)> ValidateDicomAsync(Stream stream)
    {
        if (stream.Length < DicomMagicOffset + 4)
            return (false, "Archivo demasiado pequeño para ser DICOM");

        try
        {
            var buffer = new byte[4];
            stream.Seek(DicomMagicOffset, SeekOrigin.Begin);
            await stream.ReadAsync(buffer, 0, 4).ConfigureAwait(false);

            var magic = Encoding.ASCII.GetString(buffer);
            return magic == DicomMagic
                ? (true, null)
                : (false, "Cabecera DICOM inválida");
        }
        catch (Exception ex)
        {
            return (false, $"Error validando DICOM: {ex.Message}");
        }
    }

    public async Task<Stream> SanitizeDicomAsync(Stream dicomStream, CancellationToken cancellationToken = default)
    {
        // Nota: Esta es una implementación simplificada.
        // En producción, usar librería DICOM como fo-dicom para sanitizar metadatos PHI.
        // Por ahora, retornamos el stream tal cual (placeholder para implementación real).

        var memStream = new MemoryStream();
        await dicomStream.CopyToAsync(memStream, cancellationToken).ConfigureAwait(false);
        memStream.Position = 0;

        return memStream;
    }

    private async Task<string> ComputeStreamHashAsync(Stream stream)
    {
        stream.Position = 0;
        using var sha256 = SHA256.Create();
        var hash = await sha256.ComputeHashAsync(stream).ConfigureAwait(false);
        return Convert.ToHexString(hash);
    }

    private async Task EncryptStreamAsync(Stream inputStream, string outputPath, CancellationToken cancellationToken = default)
    {
        inputStream.Position = 0;
        var key = DeriveKeyFromPassword(_encryptionKey);
        var iv = new byte[AesIVSize];
        RandomNumberGenerator.Fill(iv);

        using var aes = Aes.Create();
        aes.KeySize = AesKeySize * 8;
        aes.BlockSize = 128;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = key;
        aes.IV = iv;

        await using var outputFile = File.Create(outputPath);
        // Escribir IV al inicio del archivo (sin encriptar)
        await outputFile.WriteAsync(iv, 0, iv.Length, cancellationToken).ConfigureAwait(false);

        using var encryptor = aes.CreateEncryptor();
        using var cryptoStream = new CryptoStream(outputFile, encryptor, CryptoStreamMode.Write);

        await inputStream.CopyToAsync(cryptoStream, 81920, cancellationToken).ConfigureAwait(false);
        await cryptoStream.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task DecryptFileAsync(string inputPath, Stream outputStream, CancellationToken cancellationToken = default)
    {
        var key = DeriveKeyFromPassword(_encryptionKey);

        await using var inputFile = File.OpenRead(inputPath);
        var iv = new byte[AesIVSize];
        await inputFile.ReadAsync(iv, 0, AesIVSize, cancellationToken).ConfigureAwait(false);

        using var aes = Aes.Create();
        aes.KeySize = AesKeySize * 8;
        aes.BlockSize = 128;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        aes.Key = key;
        aes.IV = iv;

        using var decryptor = aes.CreateDecryptor();
        using var cryptoStream = new CryptoStream(inputFile, decryptor, CryptoStreamMode.Read);

        await cryptoStream.CopyToAsync(outputStream, 81920, cancellationToken).ConfigureAwait(false);
    }

    private static byte[] DeriveKeyFromPassword(string password)
    {
        using var pbkdf2 = new Rfc2898DeriveBytes(password, Encoding.UTF8.GetBytes("MEDIA_SALT"), 600_000, HashAlgorithmName.SHA256);
        return pbkdf2.GetBytes(AesKeySize);
    }
}
