namespace OS.Application.Interfaces;

/// <summary>
/// Servicio de importación de datos desde sistemas heredados.
/// Módulo exclusivo de administrador.
/// </summary>
public interface IDataImportService
{
    /// <summary>
    /// Importa datos desde archivo CSV.
    /// </summary>
    Task<ImportResult> ImportFromCsvAsync(string filePath, ImportConfiguration configuration);

    /// <summary>
    /// Importa datos desde archivo Excel.
    /// </summary>
    Task<ImportResult> ImportFromExcelAsync(string filePath, ImportConfiguration configuration);

    /// <summary>
    /// Importa datos desde base de datos SQL Server.
    /// </summary>
    Task<ImportResult> ImportFromSqlServerAsync(string connectionString, ImportConfiguration configuration);

    /// <summary>
    /// Importa datos desde base de datos MySQL.
    /// </summary>
    Task<ImportResult> ImportFromMySqlAsync(string connectionString, ImportConfiguration configuration);

    /// <summary>
    /// Importa datos desde base de datos PostgreSQL.
    /// </summary>
    Task<ImportResult> ImportFromPostgreSqlAsync(string connectionString, ImportConfiguration configuration);

    /// <summary>
    /// Valida un archivo de importación antes de procesarlo.
    /// </summary>
    Task<ValidationResult> ValidateImportFileAsync(string filePath, ImportConfiguration configuration);

    /// <summary>
    /// Valida conectividad a una base de datos de origen.
    /// </summary>
    Task<ValidationResult> ValidateDatabaseConnectionAsync(
        MigrationDatabaseSourceKind sourceKind,
        string connectionString,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Configuración de importación.
/// </summary>
public class ImportConfiguration
{
    /// <summary>
    /// Tipo de entidad a importar.
    /// </summary>
    public ImportEntityType EntityType { get; set; }

    /// <summary>
    /// Mapeo de columnas (origen -> destino).
    /// </summary>
    public Dictionary<string, string> ColumnMapping { get; set; } = new();

    /// <summary>
    /// Indica si debe actualizar registros existentes.
    /// </summary>
    public bool UpdateExisting { get; set; } = false;

    /// <summary>
    /// Indica si debe crear registros nuevos.
    /// </summary>
    public bool CreateNew { get; set; } = true;

    /// <summary>
    /// Indica si debe validar antes de importar.
    /// </summary>
    public bool ValidateBeforeImport { get; set; } = true;

    /// <summary>
    /// Indica si debe aplicar cifrado a datos sensibles.
    /// </summary>
    public bool EncryptSensitiveData { get; set; } = false;

    /// <summary>
    /// ID del usuario que realiza la importación.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Perfil de mapeo para importación desde bases SQL heterogéneas.
    /// </summary>
    public string? MigrationProfileId { get; set; }

    /// <summary>
    /// Archiva el archivo origen comprimido y cifrado tras importación exitosa.
    /// </summary>
    public bool ArchiveSourceArtifact { get; set; } = true;
}

/// <summary>
/// Tipos de entidad para importación.
/// </summary>
public enum ImportEntityType
{
    Patients,
    MedicalRecords,
    Users,
    Appointments,
    Inventory,
    Billing,
    Laboratory,
    Imaging
}

/// <summary>
/// Resultado de importación.
/// </summary>
public class ImportResult
{
    public bool Success { get; set; }
    public int TotalRecords { get; set; }
    public int ImportedRecords { get; set; }
    public int SkippedRecords { get; set; }
    public int FailedRecords { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public DateTime ImportStartedAt { get; set; }
    public DateTime ImportCompletedAt { get; set; }
    public Guid? JobId { get; set; }
    public string? SourceIntegrityHash { get; set; }
    public string? ArtifactPath { get; set; }
}

/// <summary>
/// Resultado de validación.
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; set; }
    public int TotalRecords { get; set; }
    public int ValidRecords { get; set; }
    public int InvalidRecords { get; set; }
    public List<ValidationError> Errors { get; set; } = new();
}

/// <summary>
/// Error de validación.
/// </summary>
public class ValidationError
{
    public int RowNumber { get; set; }
    public string Field { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public string? Value { get; set; }
}
