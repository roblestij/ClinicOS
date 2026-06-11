using OS.Domain.Common;

namespace OS.Domain.Migration;

/// <summary>
/// Registro de trazabilidad de una ejecución de migración/importación.
/// </summary>
public class MigrationJobRun : AggregateRoot
{
    public string SourceKind { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid PerformedByUserId { get; set; }
    public string? MigrationProfileId { get; set; }
    public string SourceReference { get; set; } = string.Empty;
    public string SourceIntegrityHash { get; set; } = string.Empty;
    public string? ArtifactStoragePath { get; set; }
    public bool ArtifactCompressed { get; set; }
    public bool ArtifactEncrypted { get; set; }
    public int TotalRecords { get; set; }
    public int ImportedRecords { get; set; }
    public int SkippedRecords { get; set; }
    public int FailedRecords { get; set; }
    public bool Success { get; set; }
    public string Status { get; set; } = "Running";
    public string? ErrorSummary { get; set; }
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
}
