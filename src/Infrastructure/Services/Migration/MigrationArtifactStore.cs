using System.IO.Compression;
using OS.Domain.Interfaces;

namespace OS.Infrastructure.Services.Migration;

/// <summary>
/// Comprime y cifra artefactos de origen de migración para trazabilidad forense.
/// </summary>
public sealed class MigrationArtifactStore
{
    private readonly IEncryptionService? _encryption;

    public MigrationArtifactStore(IEncryptionService? encryption = null)
    {
        _encryption = encryption;
    }

    public async Task<(string Path, bool Compressed, bool Encrypted)> ArchiveFileAsync(
        string sourceFilePath,
        Guid jobId,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(sourceFilePath))
            throw new FileNotFoundException("Migration source file not found.", sourceFilePath);

        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "ClinicOS",
            "migration-artifacts");
        Directory.CreateDirectory(directory);

        var artifactPath = Path.Combine(directory, $"{jobId:N}.migpkg");
        var rawBytes = await File.ReadAllBytesAsync(sourceFilePath, cancellationToken);

        await using var compressed = new MemoryStream();
        await using (var gzip = new GZipStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            await gzip.WriteAsync(rawBytes, cancellationToken);
        }

        var payload = compressed.ToArray();
        var encrypted = false;

        if (_encryption is not null)
        {
            payload = _encryption.EncryptBytes(payload);
            encrypted = true;
        }

        await File.WriteAllBytesAsync(artifactPath, payload, cancellationToken);
        return (artifactPath, true, encrypted);
    }
}
