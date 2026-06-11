using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Migration;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Services.Migration;

public sealed class MigrationTraceabilityService : IMigrationTraceabilityService
{
    private readonly ClinicDbContext _db;
    private readonly IAuditService _audit;

    public MigrationTraceabilityService(ClinicDbContext db, IAuditService audit)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    }

    public async Task<MigrationJobRun> StartJobAsync(
        string sourceKind,
        ImportEntityType entityType,
        Guid performedByUserId,
        string sourceReference,
        string sourceIntegrityHash,
        string? migrationProfileId = null,
        CancellationToken cancellationToken = default)
    {
        var job = new MigrationJobRun
        {
            SourceKind = sourceKind,
            EntityType = entityType.ToString(),
            PerformedByUserId = performedByUserId,
            MigrationProfileId = migrationProfileId,
            SourceReference = sourceReference,
            SourceIntegrityHash = sourceIntegrityHash,
            Status = "Running",
            CreatedBy = performedByUserId
        };

        _db.Set<MigrationJobRun>().Add(job);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync(
            "MIGRATION",
            "JOB_STARTED",
            $"{sourceKind}/{entityType} hash={sourceIntegrityHash[..Math.Min(12, sourceIntegrityHash.Length)]}",
            performedByUserId,
            cancellationToken);

        return job;
    }

    public async Task CompleteJobAsync(
        Guid jobId,
        ImportResult result,
        string? artifactPath,
        bool artifactCompressed,
        bool artifactEncrypted,
        CancellationToken cancellationToken = default)
    {
        var job = await _db.Set<MigrationJobRun>().FirstOrDefaultAsync(j => j.Id == jobId, cancellationToken);
        if (job is null)
            return;

        job.TotalRecords = result.TotalRecords;
        job.ImportedRecords = result.ImportedRecords;
        job.SkippedRecords = result.SkippedRecords;
        job.FailedRecords = result.FailedRecords;
        job.Success = result.Success;
        job.Status = result.Success ? "Completed" : "Failed";
        job.ErrorSummary = result.Errors.Count > 0 ? string.Join("; ", result.Errors.Take(5)) : null;
        job.ArtifactStoragePath = artifactPath;
        job.ArtifactCompressed = artifactCompressed;
        job.ArtifactEncrypted = artifactEncrypted;
        job.CompletedAtUtc = DateTime.UtcNow;
        job.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync(
            "MIGRATION",
            result.Success ? "JOB_COMPLETED" : "JOB_FAILED",
            $"{job.SourceKind}: {result.ImportedRecords}/{result.TotalRecords}",
            job.PerformedByUserId,
            cancellationToken);
    }

    public async Task<IReadOnlyList<MigrationJobRun>> GetRecentJobsAsync(int limit = 25, CancellationToken cancellationToken = default)
    {
        return await _db.Set<MigrationJobRun>()
            .AsNoTracking()
            .OrderByDescending(j => j.StartedAtUtc)
            .Take(Math.Max(1, limit))
            .ToListAsync(cancellationToken);
    }
}
