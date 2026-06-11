using OS.Domain.Migration;

namespace OS.Application.Interfaces;

public enum MigrationDatabaseSourceKind
{
    SqlServer,
    MySql,
    PostgreSql
}

public interface IMigrationTraceabilityService
{
    Task<MigrationJobRun> StartJobAsync(
        string sourceKind,
        ImportEntityType entityType,
        Guid performedByUserId,
        string sourceReference,
        string sourceIntegrityHash,
        string? migrationProfileId = null,
        CancellationToken cancellationToken = default);

    Task CompleteJobAsync(
        Guid jobId,
        ImportResult result,
        string? artifactPath,
        bool artifactCompressed,
        bool artifactEncrypted,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MigrationJobRun>> GetRecentJobsAsync(int limit = 25, CancellationToken cancellationToken = default);
}
