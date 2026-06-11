using System.Security.Cryptography;
using System.Text;

namespace OS.Infrastructure.Services.Migration;

internal static class MigrationIntegrityHelper
{
    public static async Task<string> ComputeFileSha256Async(string filePath, CancellationToken cancellationToken = default)
    {
        await using var stream = File.OpenRead(filePath);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken);
        return Convert.ToHexString(hash);
    }

    public static string ComputeConnectionFingerprint(string connectionString)
    {
        var normalized = connectionString.Trim();
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexString(hash);
    }

    public static string MaskConnectionReference(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            return "database";

        var parts = connectionString.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var masked = parts
            .Select(part =>
            {
                var idx = part.IndexOf('=');
                if (idx <= 0)
                    return part;

                var key = part[..idx];
                if (key.Contains("password", StringComparison.OrdinalIgnoreCase)
                    || key.Contains("pwd", StringComparison.OrdinalIgnoreCase)
                    || key.Contains("secret", StringComparison.OrdinalIgnoreCase))
                {
                    return $"{key}=***";
                }

                return part;
            });

        return string.Join(';', masked);
    }

    public static string GetFileReference(string filePath) =>
        Path.GetFileName(filePath);
}
