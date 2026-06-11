using OS.Application.Interfaces;

namespace OS.Infrastructure.Services.Migration;

internal sealed class MigrationImportExecutor
{
    private readonly IMigrationTraceabilityService _traceability;
    private readonly MigrationArtifactStore _artifacts;

    public MigrationImportExecutor(
        IMigrationTraceabilityService traceability,
        MigrationArtifactStore artifacts)
    {
        _traceability = traceability;
        _artifacts = artifacts;
    }

    public async Task<ImportResult> ExecuteAsync(
        string sourceKind,
        ImportConfiguration configuration,
        string sourceReference,
        string integrityHash,
        Func<Task<ImportResult>> importAction,
        string? sourceFilePath = null,
        CancellationToken cancellationToken = default)
    {
        var job = await _traceability.StartJobAsync(
            sourceKind,
            configuration.EntityType,
            configuration.UserId,
            sourceReference,
            integrityHash,
            configuration.MigrationProfileId,
            cancellationToken);

        try
        {
            var result = await importAction();
            string? artifactPath = null;
            var compressed = false;
            var encrypted = false;

            if (result.Success
                && configuration.ArchiveSourceArtifact
                && !string.IsNullOrWhiteSpace(sourceFilePath)
                && File.Exists(sourceFilePath))
            {
                (artifactPath, compressed, encrypted) = await _artifacts.ArchiveFileAsync(
                    sourceFilePath,
                    job.Id,
                    cancellationToken);
            }

            await _traceability.CompleteJobAsync(
                job.Id,
                result,
                artifactPath,
                compressed,
                encrypted,
                cancellationToken);

            result.JobId = job.Id;
            result.SourceIntegrityHash = integrityHash;
            result.ArtifactPath = artifactPath;
            return result;
        }
        catch (Exception ex)
        {
            var failed = new ImportResult
            {
                Success = false,
                ImportStartedAt = DateTime.UtcNow,
                ImportCompletedAt = DateTime.UtcNow,
                Errors = { ex.Message },
                JobId = job.Id,
                SourceIntegrityHash = integrityHash
            };

            await _traceability.CompleteJobAsync(job.Id, failed, null, false, false, cancellationToken);
            return failed;
        }
    }
}
