using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Infrastructure.Backup;
using OS.Infrastructure.Data;

namespace ClinicOS.Resilience;

public sealed class BackupService : IBackupService
{
    private const int SaltSize = 16;
    private const int IvSize = 16;
    private const int KeySize = 32;
    private const int Pbkdf2Iterations = 600_000;
    private const string FileMagic = "CLINICOSBK";

    private readonly IAuditService _auditService;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly string _postgresBinDirectory;
    private readonly string _backupPassword;

    public BackupService(
        IAuditService auditService,
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration)
    {
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

        _postgresBinDirectory = configuration["Postgres:BinDirectory"]
            ?? Path.Combine(AppContext.BaseDirectory, "Database", "bin");

        _backupPassword = configuration["Backup:Password"]
            ?? Environment.GetEnvironmentVariable("BACKUP_PASSWORD")
            ?? throw new InvalidOperationException("No se ha configurado la contraseña para el servicio de backup.");
    }

    public async Task<BackupResult> CreateBackupAsync(BackupStorageLocation location, string destinationPath)
    {
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new ArgumentException("El destino de backup no puede ser nulo o vacío.", nameof(destinationPath));

        Directory.CreateDirectory(destinationPath);
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
        var backupFileName = $"clinicospg_backup_{timestamp}.clinicbak";
        var backupFilePath = Path.Combine(destinationPath, backupFileName);
        var tempFilePath = backupFilePath + ".tmp";

        try
        {
            await using var outputStream = new FileStream(tempFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
            var salt = GenerateRandomBytes(SaltSize);
            var iv = GenerateRandomBytes(IvSize);
            var key = DeriveKey(_backupPassword, salt);

            await WriteBackupHeaderAsync(outputStream, salt, iv).ConfigureAwait(false);

            using var aes = Aes.Create();
            aes.KeySize = KeySize * 8;
            aes.BlockSize = 128;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = key;
            aes.IV = iv;

            using var cryptoStream = new CryptoStream(outputStream, aes.CreateEncryptor(), CryptoStreamMode.Write);
            await ExecutePgDumpAsync(cryptoStream).ConfigureAwait(false);
            await cryptoStream.FlushAsync().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            if (File.Exists(tempFilePath))
                File.Delete(tempFilePath);

            await _auditService.LogErrorAsync(
                "BACKUP",
                "BACKUP_FAILED",
                $"Fallo durante el backup: {exception.Message}",
                "SYSTEM").ConfigureAwait(false);

            return new BackupResult
            {
                Success = false,
                ErrorMessage = exception.Message,
                BackupTime = DateTime.UtcNow
            };
        }

        File.Move(tempFilePath, backupFilePath, overwrite: true);
        var checksum = await ComputeFileChecksumAsync(backupFilePath).ConfigureAwait(false);

        await RecordBackupEventAsync(backupFilePath, checksum).ConfigureAwait(false);

        return new BackupResult
        {
            Success = true,
            BackupTime = DateTime.UtcNow,
            BackupFilePath = backupFilePath,
            Checksum = checksum,
            FileSizeBytes = new FileInfo(backupFilePath).Length
        };
    }

    public Task<bool> RestoreBackupAsync(string backupFilePath, string password)
    {
        throw new NotSupportedException("La restauración directa de backups no está implementada en este servicio. Use el comando de recuperación del sistema.");
    }

    public async Task<bool> VerifyBackupIntegrityAsync(string backupFilePath, string expectedChecksum)
    {
        if (string.IsNullOrWhiteSpace(backupFilePath))
            throw new ArgumentException("La ruta de backup no puede ser nula o vacía.", nameof(backupFilePath));

        if (!File.Exists(backupFilePath))
            return false;

        var currentChecksum = await ComputeFileChecksumAsync(backupFilePath).ConfigureAwait(false);
        return string.Equals(currentChecksum, expectedChecksum, StringComparison.OrdinalIgnoreCase);
    }

    public Task<BackupInfo?> GetBackupInfoAsync(string backupFilePath)
    {
        if (string.IsNullOrWhiteSpace(backupFilePath) || !File.Exists(backupFilePath))
            return Task.FromResult<BackupInfo?>(null);

        var fileInfo = new FileInfo(backupFilePath);
        return Task.FromResult<BackupInfo?>(new BackupInfo
        {
            FilePath = fileInfo.FullName,
            Checksum = string.Empty,
            FileSizeBytes = fileInfo.Length,
            BackupTime = fileInfo.CreationTimeUtc,
            Location = BackupStorageLocation.LocalDisk
        });
    }

    public Task<List<BackupInfo>> ListBackupsAsync(string localBackupDirectory)
    {
        if (string.IsNullOrWhiteSpace(localBackupDirectory) || !Directory.Exists(localBackupDirectory))
            return Task.FromResult(new List<BackupInfo>());

        var backups = Directory.EnumerateFiles(localBackupDirectory, "*.clinicbak")
            .Select(file => new BackupInfo
            {
                FilePath = Path.GetFullPath(file),
                Checksum = string.Empty,
                FileSizeBytes = new FileInfo(file).Length,
                BackupTime = File.GetCreationTimeUtc(file),
                Location = BackupStorageLocation.LocalDisk
            })
            .ToList();

        return Task.FromResult(backups);
    }

    public Task<bool> DeleteBackupAsync(string backupFilePath)
    {
        if (string.IsNullOrWhiteSpace(backupFilePath) || !File.Exists(backupFilePath))
            return Task.FromResult(false);

        File.Delete(backupFilePath);
        return Task.FromResult(true);
    }

    public Task<int> CleanupOldBackupsAsync(string directoryPath, int retentionDays)
    {
        if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
            return Task.FromResult(0);

        var threshold = DateTime.UtcNow.AddDays(-retentionDays);
        var removed = 0;

        foreach (var file in Directory.EnumerateFiles(directoryPath, "*.clinicbak"))
        {
            if (File.GetCreationTimeUtc(file) < threshold)
            {
                File.Delete(file);
                removed++;
            }
        }

        return Task.FromResult(removed);
    }

    private static async Task WriteBackupHeaderAsync(Stream output, byte[] salt, byte[] iv)
    {
        var header = Encoding.ASCII.GetBytes(FileMagic);
        await output.WriteAsync(header).ConfigureAwait(false);
        await output.WriteAsync(salt).ConfigureAwait(false);
        await output.WriteAsync(iv).ConfigureAwait(false);
    }

    private Task ExecutePgDumpAsync(Stream outputStream)
    {
        var pgDumpPath = Path.Combine(_postgresBinDirectory, "pg_dumpall.exe");

        if (!File.Exists(pgDumpPath))
            throw new FileNotFoundException("No se encontró pg_dumpall.exe para ejecutar el backup.", pgDumpPath);

        var processStartInfo = new ProcessStartInfo(pgDumpPath)
        {
            Arguments = "-h 127.0.0.1 -p 5432 -U postgres --no-password",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(processStartInfo)
            ?? throw new InvalidOperationException("No se pudo iniciar el proceso de pg_dumpall.");

        var copyTask = process.StandardOutput.BaseStream.CopyToAsync(outputStream);
        var errorTask = process.StandardError.ReadToEndAsync();

        Task.WaitAll(copyTask, errorTask);
        process.WaitForExit();

        if (process.ExitCode != 0)
            throw new InvalidOperationException($"pg_dumpall falló con código {process.ExitCode}: {errorTask.Result}");

        return Task.CompletedTask;
    }

    private static byte[] DeriveKey(string password, byte[] salt)
    {
        using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Pbkdf2Iterations, HashAlgorithmName.SHA256);
        return pbkdf2.GetBytes(KeySize);
    }

    private static byte[] GenerateRandomBytes(int length)
    {
        var buffer = new byte[length];
        RandomNumberGenerator.Fill(buffer);
        return buffer;
    }

    private static async Task<string> ComputeFileChecksumAsync(string path)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var sha256 = SHA256.Create();
        var checksum = await sha256.ComputeHashAsync(stream).ConfigureAwait(false);
        return Convert.ToHexString(checksum);
    }

    private async Task RecordBackupEventAsync(string backupFilePath, string checksum)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var auditDbContext = scope.ServiceProvider.GetRequiredService<AuditDbContext>();

        await auditDbContext.BackupEvents.AddAsync(new BackupEvent
        {
            BackupType = "pg_dumpall",
            Status = "SUCCESS",
            FilePath = backupFilePath,
            FileSizeBytes = new FileInfo(backupFilePath).Length,
            StartedAtUtc = DateTime.UtcNow,
            CompletedAtUtc = DateTime.UtcNow,
            VerificationHash = checksum,
            TriggeredByUserId = "SYSTEM"
        }).ConfigureAwait(false);

        await auditDbContext.SaveChangesAsync().ConfigureAwait(false);
    }
}
