using System.Text;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using AppAuditService = OS.Application.Interfaces.IAuditService;
using OS.Infrastructure.Data;
using OS.Infrastructure.Services;
using OS.Infrastructure.Services.Migration;

namespace OS.Tests;

internal static class MigrationTestFactory
{
    public static DataImportService CreateImportService(ClinicDbContext context, AppAuditService audit) =>
        new(
            context,
            audit,
            new MigrationProfileCatalog(),
            new MigrationTraceabilityService(context, audit),
            new TestEncryption());

    public static MigrationArtifactStore CreateArtifactStore() =>
        new(new TestEncryption());

    internal sealed class TestAudit : AppAuditService
    {
        public Task LogAsync(string action, string entityType, string? entityId = null, string? oldValues = null, string? newValues = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LogAuditAsync(string userId, string action, string entityType, string? entityId, string? oldValues, string? newValues, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IEnumerable<AuditLog>> GetAuditLogsAsync(string entityType, string? entityId = null, CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<AuditLog>>(Array.Empty<AuditLog>());
        public Task LogInfoAsync(string entityType, string action, string? message = null, object? userId = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LogWarningAsync(string entityType, string action, string? message = null, object? userId = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LogErrorAsync(string entityType, string action, string? message = null, object? userId = null, Exception? exception = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LogCriticalAsync(string entityType, string action, string? message = null, object? userId = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IEnumerable<AuditLog>> GetUserAuditLogsAsync(string userId, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<AuditLog>>(Array.Empty<AuditLog>());
        public Task<IEnumerable<AuditLog>> GetRecentAuditLogsAsync(int count = 20, CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<AuditLog>>(Array.Empty<AuditLog>());
        public Task<bool> ValidateAuditLogIntegrityAsync(AuditLog auditLog) => Task.FromResult(true);
        public Task<int> PurgeOldAuditLogsAsync(int daysToKeep, CancellationToken cancellationToken = default) => Task.FromResult(0);
    }

    private sealed class TestEncryption : OS.Domain.Interfaces.IEncryptionService
    {
        public string Encrypt(string plainText) =>
            Convert.ToBase64String(Encoding.UTF8.GetBytes(plainText));

        public string Decrypt(string cipherText) =>
            Encoding.UTF8.GetString(Convert.FromBase64String(cipherText));

        public byte[] EncryptBytes(byte[] data) => data.ToArray();

        public byte[] DecryptBytes(byte[] data) => data.ToArray();

        public string DeriveKeyFromHardware(string hardwareId) => hardwareId;
    }
}
