using ClosedXML.Excel;
using Microsoft.Data.SqlClient;
using MySqlConnector;
using Npgsql;
using OS.Application.Interfaces;
using OS.Infrastructure.Data;
using OS.Infrastructure.Services.Migration;
using Serilog;
using System.Data.Common;

namespace OS.Infrastructure.Services;

/// <summary>
/// Implementación del servicio de importación de datos desde sistemas heredados.
/// Módulo exclusivo de administrador.
/// </summary>
public class DataImportService : IDataImportService
{
    private readonly ClinicDbContext _dbContext;
    private readonly IAuditService _auditService;
    private readonly DataImportRowImporter _importer;
    private readonly DataImportDatabaseReader _databaseReader;
    private readonly MigrationImportExecutor _executor;

    public DataImportService(
        ClinicDbContext dbContext,
        IAuditService auditService,
        IMigrationProfileCatalog profileCatalog,
        IMigrationTraceabilityService traceability,
        OS.Domain.Interfaces.IEncryptionService encryptionService)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _auditService = auditService;
        _importer = new DataImportRowImporter(dbContext, encryptionService);
        _databaseReader = new DataImportDatabaseReader(_importer, profileCatalog);
        _executor = new MigrationImportExecutor(traceability, new MigrationArtifactStore(encryptionService));
    }

    public Task<ImportResult> ImportFromCsvAsync(string filePath, ImportConfiguration configuration) =>
        ImportFileTrackedAsync(filePath, configuration, "CSV", ImportFromCsvCoreAsync);

    public Task<ImportResult> ImportFromExcelAsync(string filePath, ImportConfiguration configuration) =>
        ImportFileTrackedAsync(filePath, configuration, "EXCEL", ImportFromExcelCoreAsync);

    private async Task<ImportResult> ImportFileTrackedAsync(
        string filePath,
        ImportConfiguration configuration,
        string sourceKind,
        Func<string, ImportConfiguration, Task<ImportResult>> coreImport)
    {
        if (!File.Exists(filePath))
        {
            return new ImportResult
            {
                Success = false,
                Errors = { $"File not found: {filePath}" },
                ImportStartedAt = DateTime.UtcNow,
                ImportCompletedAt = DateTime.UtcNow
            };
        }

        var hash = await MigrationIntegrityHelper.ComputeFileSha256Async(filePath);
        return await _executor.ExecuteAsync(
            sourceKind,
            configuration,
            MigrationIntegrityHelper.GetFileReference(filePath),
            hash,
            () => coreImport(filePath, configuration),
            filePath);
    }

    private async Task<ImportResult> ImportFromCsvCoreAsync(string filePath, ImportConfiguration configuration)
    {
        var result = new ImportResult { ImportStartedAt = DateTime.UtcNow };

        try
        {

            var lines = await File.ReadAllLinesAsync(filePath);
            result.TotalRecords = Math.Max(0, lines.Length - 1); // Excluir header

            if (configuration.ValidateBeforeImport)
            {
                var validationResult = await ValidateImportFileAsync(filePath, configuration);
                if (!validationResult.IsValid)
                {
                    result.Success = false;
                    result.Errors = validationResult.Errors.Select(e => $"Fila {e.RowNumber}: {e.ErrorMessage}").ToList();
                    return result;
                }
            }

            for (int i = 1; i < lines.Length; i++)
            {
                var values = lines[i].Split(',');
                if (values.Length < 2)
                {
                    result.FailedRecords++;
                    continue;
                }

                if (await ImportCsvRowAsync(values, configuration, CancellationToken.None))
                    result.ImportedRecords++;
                else
                    result.FailedRecords++;
            }

            result.Success = true;
            result.ImportCompletedAt = DateTime.UtcNow;
            await _auditService.LogInfoAsync(
                "DATA_IMPORT",
                "CSV_IMPORT_SUCCESS",
                $"Importación CSV completada: {result.ImportedRecords} registros",
                configuration.UserId);
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Errors.Add(ex.Message);
            Log.Error(ex, "Error al importar CSV");
            await _auditService.LogErrorAsync("DATA_IMPORT", "CSV_IMPORT_FAILED", ex.Message, configuration.UserId, ex);
        }

        return result;
    }

    private async Task<ImportResult> ImportFromExcelCoreAsync(string filePath, ImportConfiguration configuration)
    {
        var result = new ImportResult { ImportStartedAt = DateTime.UtcNow };

        try
        {
            using var workbook = new XLWorkbook(filePath);
            var worksheet = workbook.Worksheets.FirstOrDefault();
            if (worksheet == null)
                throw new InvalidOperationException("Excel file does not contain any worksheets.");

            var rows = worksheet.RangeUsed()?.RowsUsed().Skip(1) ?? Enumerable.Empty<IXLRangeRow>();
            var rowList = rows.ToList();
            result.TotalRecords = rowList.Count;

            if (configuration.ValidateBeforeImport)
            {
                var errors = new List<string>();
                for (var index = 0; index < rowList.Count; index++)
                {
                    var row = rowList[index];
                    if (!row.CellsUsed().Any())
                    {
                        errors.Add($"Fila {index + 2} está vacía");
                    }
                }

                if (errors.Any())
                {
                    result.Success = false;
                    result.Errors.AddRange(errors);
                    return result;
                }
            }

            foreach (var row in rowList)
            {
                if (!row.CellsUsed().Any())
                {
                    result.FailedRecords++;
                    continue;
                }

                var values = row.CellsUsed().Select(c => c.GetString() ?? string.Empty).ToArray();
                if (await ImportCsvRowAsync(values, configuration, CancellationToken.None))
                    result.ImportedRecords++;
                else
                    result.FailedRecords++;
            }

            result.Success = true;
            result.ImportCompletedAt = DateTime.UtcNow;
            await _auditService.LogInfoAsync(
                "DATA_IMPORT",
                "EXCEL_IMPORT_SUCCESS",
                $"Importación Excel completada: {result.ImportedRecords} registros",
                configuration.UserId);
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Errors.Add(ex.Message);
            Log.Error(ex, "Error al importar Excel");
            await _auditService.LogErrorAsync("DATA_IMPORT", "EXCEL_IMPORT_FAILED", ex.Message, configuration.UserId, ex);
        }

        return result;
    }

    public Task<ImportResult> ImportFromSqlServerAsync(string connectionString, ImportConfiguration configuration) =>
        ImportFromDatabaseTrackedAsync(connectionString, configuration, DatabaseSourceType.SqlServer, "SQLSERVER");

    public Task<ImportResult> ImportFromMySqlAsync(string connectionString, ImportConfiguration configuration) =>
        ImportFromDatabaseTrackedAsync(connectionString, configuration, DatabaseSourceType.MySql, "MYSQL");

    public Task<ImportResult> ImportFromPostgreSqlAsync(string connectionString, ImportConfiguration configuration) =>
        ImportFromDatabaseTrackedAsync(connectionString, configuration, DatabaseSourceType.PostgreSql, "POSTGRESQL");

    private Task<ImportResult> ImportFromDatabaseTrackedAsync(
        string connectionString,
        ImportConfiguration configuration,
        DatabaseSourceType sourceType,
        string sourceKind)
    {
        var fingerprint = MigrationIntegrityHelper.ComputeConnectionFingerprint(connectionString);
        var reference = MigrationIntegrityHelper.MaskConnectionReference(connectionString);
        return _executor.ExecuteAsync(
            sourceKind,
            configuration,
            reference,
            fingerprint,
            () => ImportFromDatabaseAsync(connectionString, configuration, sourceType));
    }

    public async Task<ValidationResult> ValidateImportFileAsync(string filePath, ImportConfiguration configuration)
    {
        var result = new ValidationResult();

        try
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Import file not found", filePath);

            var extension = Path.GetExtension(filePath).ToLowerInvariant();
            if (extension == ".xlsx" || extension == ".xls")
            {
                using var workbook = new XLWorkbook(filePath);
                var worksheet = workbook.Worksheets.FirstOrDefault();
                if (worksheet == null)
                    throw new InvalidOperationException("Excel file does not contain any worksheets.");

                var rows = worksheet.RangeUsed()?.RowsUsed().Skip(1) ?? Enumerable.Empty<IXLRangeRow>();
                var rowList = rows.ToList();
                result.TotalRecords = rowList.Count;

                for (var index = 0; index < rowList.Count; index++)
                {
                    var row = rowList[index];
                    if (!row.CellsUsed().Any())
                    {
                        result.Errors.Add(new ValidationError
                        {
                            RowNumber = index + 2,
                            Field = "General",
                            ErrorMessage = "Fila vacía o inválida"
                        });
                        result.InvalidRecords++;
                    }
                    else
                    {
                        result.ValidRecords++;
                    }
                }
            }
            else
            {
                var lines = await File.ReadAllLinesAsync(filePath);
                result.TotalRecords = Math.Max(0, lines.Length - 1);

                for (int i = 1; i < lines.Length; i++)
                {
                    var values = lines[i].Split(',');
                    if (values.Length < 2)
                    {
                        result.Errors.Add(new ValidationError
                        {
                            RowNumber = i,
                            Field = "General",
                            ErrorMessage = "Fila con formato incorrecto"
                        });
                        result.InvalidRecords++;
                    }
                    else
                    {
                        result.ValidRecords++;
                    }
                }
            }

            result.IsValid = result.InvalidRecords == 0;
        }
        catch (Exception ex)
        {
            result.IsValid = false;
            result.Errors.Add(new ValidationError
            {
                RowNumber = 0,
                Field = "File",
                ErrorMessage = ex.Message
            });
        }

        return result;
    }

    public async Task<ValidationResult> ValidateDatabaseConnectionAsync(
        MigrationDatabaseSourceKind sourceKind,
        string connectionString,
        CancellationToken cancellationToken = default)
    {
        var result = new ValidationResult();

        try
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentException("Connection string is required.", nameof(connectionString));

            var dbSource = MapDatabaseSource(sourceKind);
            await using var connection = CreateDbConnection(dbSource, connectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = dbSource == DatabaseSourceType.SqlServer ? "SELECT 1" : "SELECT 1";
            _ = await command.ExecuteScalarAsync(cancellationToken);

            result.IsValid = true;
            result.ValidRecords = 1;
            result.TotalRecords = 1;
        }
        catch (Exception ex)
        {
            result.IsValid = false;
            result.InvalidRecords = 1;
            result.TotalRecords = 1;
            result.Errors.Add(new ValidationError
            {
                RowNumber = 0,
                Field = "Connection",
                ErrorMessage = ex.Message
            });
        }

        return result;
    }

    private async Task<ImportResult> ImportFromDatabaseAsync(string connectionString, ImportConfiguration configuration, DatabaseSourceType sourceType)
    {
        var result = new ImportResult { ImportStartedAt = DateTime.UtcNow };

        try
        {
            using var connection = CreateDbConnection(sourceType, connectionString);
            var dialect = sourceType switch
            {
                DatabaseSourceType.SqlServer => MigrationSqlDialect.SqlServer,
                DatabaseSourceType.MySql => MigrationSqlDialect.MySql,
                _ => MigrationSqlDialect.PostgreSql
            };
            result = await _databaseReader.ImportAsync(connection, configuration, _auditService, dialect, CancellationToken.None);
            result.ImportCompletedAt = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Errors.Add(ex.Message);
            Log.Error(ex, "Error al importar desde base de datos");
            await _auditService.LogErrorAsync("DATA_IMPORT", $"{sourceType.ToString().ToUpperInvariant()}_IMPORT_FAILED", ex.Message, configuration.UserId, ex);
        }

        return result;
    }

    private static DbConnection CreateDbConnection(DatabaseSourceType sourceType, string connectionString)
    {
        return sourceType switch
        {
            DatabaseSourceType.SqlServer => new SqlConnection(connectionString),
            DatabaseSourceType.MySql => new MySqlConnection(connectionString),
            DatabaseSourceType.PostgreSql => new NpgsqlConnection(connectionString),
            _ => throw new InvalidOperationException("Unsupported database source type.")
        };
    }

    private static DatabaseSourceType MapDatabaseSource(MigrationDatabaseSourceKind sourceKind) =>
        sourceKind switch
        {
            MigrationDatabaseSourceKind.SqlServer => DatabaseSourceType.SqlServer,
            MigrationDatabaseSourceKind.MySql => DatabaseSourceType.MySql,
            _ => DatabaseSourceType.PostgreSql
        };

    private static string GetTableName(ImportEntityType entityType)
    {
        return entityType switch
        {
            ImportEntityType.Patients => "patients",
            ImportEntityType.MedicalRecords => "medical_records",
            ImportEntityType.Users => "users",
            ImportEntityType.Appointments => "appointments",
            ImportEntityType.Inventory => "products",
            ImportEntityType.Billing => "invoices",
            ImportEntityType.Laboratory => "lab_orders",
            ImportEntityType.Imaging => "imaging_orders",
            _ => string.Empty
        };
    }

    private Task<bool> ImportCsvRowAsync(string[] values, ImportConfiguration configuration, CancellationToken cancellationToken)
    {
        return configuration.EntityType switch
        {
            ImportEntityType.Patients => _importer.ImportPatientRowAsync(values, configuration, cancellationToken),
            ImportEntityType.MedicalRecords => _importer.ImportMedicalRecordRowAsync(values, cancellationToken),
            ImportEntityType.Appointments => _importer.ImportAppointmentRowAsync(values, cancellationToken),
            ImportEntityType.Laboratory => _importer.ImportLabOrderRowAsync(values, cancellationToken),
            ImportEntityType.Imaging => _importer.ImportImagingOrderRowAsync(values, cancellationToken),
            _ => Task.FromResult(false)
        };
    }

    private enum DatabaseSourceType
    {
        SqlServer,
        MySql,
        PostgreSql
    }
}
