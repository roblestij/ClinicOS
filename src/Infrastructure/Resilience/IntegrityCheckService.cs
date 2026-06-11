using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using OS.Application.Interfaces;

namespace ClinicOS.Resilience;

public interface IIntegrityCheckService
{
    Task VerifyAndRestoreAsync(CancellationToken cancellationToken = default);
}

public sealed class IntegrityCheckService : IIntegrityCheckService
{
    private readonly string _postgresBinDirectory;
    private readonly string _certificateDirectory;
    private readonly string _goldenMasterDirectory;
    private readonly IAuditService _auditService;

    public IntegrityCheckService(IConfiguration configuration, IAuditService auditService)
    {
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));

        _postgresBinDirectory = configuration["Postgres:BinDirectory"]
            ?? Path.Combine(AppContext.BaseDirectory, "Database", "bin");

        _certificateDirectory = configuration["Postgres:CertificateDirectory"]
            ?? Path.Combine(AppContext.BaseDirectory, "cert");

        _goldenMasterDirectory = configuration["GoldenMaster:Directory"]
            ?? Path.Combine(AppContext.BaseDirectory, "GoldenMaster");
    }

    public async Task VerifyAndRestoreAsync(CancellationToken cancellationToken = default)
    {
        var backups = new List<string>();
        var issues = new List<string>();

        await EnsureFileAsync(
            "postgres.exe",
            Path.Combine(_postgresBinDirectory, "postgres.exe"),
            Path.Combine(_goldenMasterDirectory, "Database", "bin", "postgres.exe"),
            backups,
            issues).ConfigureAwait(false);

        await EnsureFileAsync(
            "server.crt",
            Path.Combine(_certificateDirectory, "server.crt"),
            Path.Combine(_goldenMasterDirectory, "cert", "server.crt"),
            backups,
            issues).ConfigureAwait(false);

        await EnsureFileAsync(
            "server.key",
            Path.Combine(_certificateDirectory, "server.key"),
            Path.Combine(_goldenMasterDirectory, "cert", "server.key"),
            backups,
            issues).ConfigureAwait(false);

        if (backups.Count > 0)
        {
            await _auditService.LogInfoAsync(
                "RESILIENCE",
                "INTEGRITY_RESTORED",
                string.Join("; ", backups)).ConfigureAwait(false);
        }

        if (issues.Count > 0)
        {
            await _auditService.LogWarningAsync(
                "RESILIENCE",
                "INTEGRITY_WARNING",
                string.Join("; ", issues)).ConfigureAwait(false);
        }
    }

    private async Task EnsureFileAsync(
        string friendlyName,
        string currentPath,
        string goldenMasterPath,
        List<string> restoredFiles,
        List<string> warnings)
    {
        if (!File.Exists(currentPath))
        {
            if (File.Exists(goldenMasterPath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(currentPath) ?? string.Empty);
                File.Copy(goldenMasterPath, currentPath, overwrite: true);
                restoredFiles.Add($"Restaurado {friendlyName} desde GoldenMaster.");
                return;
            }

            warnings.Add($"Archivo crítico '{friendlyName}' no existe y no se encontró GoldenMaster.");
            return;
        }

        if (!File.Exists(goldenMasterPath))
        {
            warnings.Add($"GoldenMaster para '{friendlyName}' no se encontró en '{goldenMasterPath}'.");
            return;
        }

        var currentHash = await ComputeSha256Async(currentPath).ConfigureAwait(false);
        var goldenHash = await ComputeSha256Async(goldenMasterPath).ConfigureAwait(false);

        if (!string.Equals(currentHash, goldenHash, StringComparison.OrdinalIgnoreCase))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(currentPath) ?? string.Empty);
            File.Copy(goldenMasterPath, currentPath, overwrite: true);
            restoredFiles.Add($"Reemplazado {friendlyName} con copia GoldenMaster.");
        }
    }

    private static async Task<string> ComputeSha256Async(string filePath)
    {
        await using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var sha256 = SHA256.Create();
        var hash = await sha256.ComputeHashAsync(stream).ConfigureAwait(false);
        return Convert.ToHexString(hash);
    }
}
