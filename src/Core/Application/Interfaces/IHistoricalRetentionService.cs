namespace OS.Application.Interfaces;

/// <summary>
/// Servicio de retención histórica.
/// Detecta registros con antigüedad superior a 7 años y genera informe.
/// </summary>
public interface IHistoricalRetentionService
{
    /// <summary>
    /// Genera informe de retención histórica.
    /// Detecta registros con antigüedad superior a 7 años.
    /// </summary>
    Task<HistoricalRetentionReport> GenerateRetentionReportAsync(int retentionYears = 7);

    /// <summary>
    /// Obtiene resumen de retención por tipo de entidad.
    /// </summary>
    Task<RetentionSummary> GetRetentionSummaryAsync(int retentionYears = 7);

    /// <summary>
    /// Marca separación lógica de registros &gt; retentionYears sin eliminar ni modificar el registro origen.
    /// </summary>
    Task<HistoricalSeparationResult> ApplyLogicalSeparationAsync(int retentionYears = 7, CancellationToken cancellationToken = default);
}

public sealed class HistoricalSeparationResult
{
    public int SeparatedRecords { get; set; }
    public int AlreadySeparated { get; set; }
    public DateTime CutoffDateUtc { get; set; }
}

/// <summary>
/// Informe de retención histórica.
/// </summary>
public class HistoricalRetentionReport
{
    public DateTime GeneratedAt { get; set; }
    public int RetentionYears { get; set; }
    public List<EntityRetentionInfo> EntityInfos { get; set; } = new();
    public int TotalRecords { get; set; }
    public int RetainableRecords { get; set; }
    public int ExpiringRecords { get; set; }
}

/// <summary>
/// Información de retención por entidad.
/// </summary>
public class EntityRetentionInfo
{
    public string EntityName { get; set; } = string.Empty;
    public int TotalRecords { get; set; }
    public int RetainableRecords { get; set; }
    public int ExpiringRecords { get; set; }
    public DateTime OldestRecordDate { get; set; }
    public DateTime NewestRecordDate { get; set; }
    public DateTime CutoffDate { get; set; }
}

/// <summary>
/// Resumen de retención.
/// </summary>
public class RetentionSummary
{
    public int TotalEntities { get; set; }
    public int TotalRecords { get; set; }
    public int RetainableRecords { get; set; }
    public int ExpiringRecords { get; set; }
    public double RetentionPercentage { get; set; }
}
