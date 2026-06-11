using System.Data.Common;
using OS.Application.Interfaces;
using OS.Infrastructure.Services.Migration;

namespace OS.Infrastructure.Services;

internal sealed class DataImportDatabaseReader
{
    private readonly DataImportRowImporter _importer;
    private readonly IMigrationProfileCatalog _profileCatalog;

    public DataImportDatabaseReader(DataImportRowImporter importer, IMigrationProfileCatalog profileCatalog)
    {
        _importer = importer;
        _profileCatalog = profileCatalog;
    }

    public async Task<ImportResult> ImportAsync(
        DbConnection connection,
        ImportConfiguration configuration,
        IAuditService audit,
        MigrationSqlDialect dialect,
        CancellationToken cancellationToken)
    {
        var profile = MigrationQueryBuilder.Resolve(_profileCatalog, configuration);
        if (profile.EntityType != configuration.EntityType)
            throw new InvalidOperationException("Migration profile entity type does not match import configuration.");

        var result = new ImportResult { ImportStartedAt = DateTime.UtcNow };
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = MigrationQueryBuilder.BuildSelect(profile, dialect);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            result.TotalRecords++;
            var values = ReadRow(reader, configuration.EntityType, profile.SourceColumns.Count);
            if (values is null)
            {
                result.FailedRecords++;
                continue;
            }

            var ok = await ImportRowAsync(values, configuration, configuration.EntityType, cancellationToken);
            if (ok)
                result.ImportedRecords++;
            else
                result.FailedRecords++;
        }

        result.Success = result.FailedRecords == 0 || result.ImportedRecords > 0;
        result.ImportCompletedAt = DateTime.UtcNow;
        await audit.LogInfoAsync(
            "DATA_IMPORT",
            "DATABASE_IMPORT",
            $"{configuration.EntityType}/{profile.Id}: {result.ImportedRecords}/{result.TotalRecords}",
            configuration.UserId,
            cancellationToken);

        return result;
    }

    private static string[]? ReadRow(DbDataReader reader, ImportEntityType entityType, int columnCount)
    {
        if (reader.FieldCount < columnCount)
            return null;

        try
        {
            return entityType switch
            {
                ImportEntityType.Patients => ReadStringRow(reader, 4),
                ImportEntityType.MedicalRecords => ReadMedicalRecordRow(reader),
                ImportEntityType.Appointments => ReadAppointmentRow(reader),
                ImportEntityType.Laboratory or ImportEntityType.Imaging => ReadOrderRow(reader),
                ImportEntityType.Users => ReadUserRow(reader),
                _ => null
            };
        }
        catch
        {
            return null;
        }
    }

    private static string[] ReadStringRow(DbDataReader reader, int count)
    {
        var values = new string[count];
        for (var i = 0; i < count; i++)
            values[i] = reader.IsDBNull(i) ? string.Empty : Convert.ToString(reader.GetValue(i)) ?? string.Empty;
        return values;
    }

    private static string[] ReadMedicalRecordRow(DbDataReader reader) =>
    [
        Convert.ToString(reader.GetValue(0)) ?? string.Empty,
        Convert.ToString(reader.GetValue(1)) ?? string.Empty,
        reader.IsDBNull(2) ? string.Empty : Convert.ToString(reader.GetValue(2)) ?? string.Empty,
        reader.IsDBNull(3) ? string.Empty : Convert.ToString(reader.GetValue(3)) ?? string.Empty,
        FormatDateValue(reader.GetValue(4))
    ];

    private static string[] ReadAppointmentRow(DbDataReader reader) =>
    [
        Convert.ToString(reader.GetValue(0)) ?? string.Empty,
        Convert.ToString(reader.GetValue(1)) ?? string.Empty,
        FormatDateValue(reader.GetValue(2)),
        reader.IsDBNull(3) ? string.Empty : Convert.ToString(reader.GetValue(3)) ?? string.Empty
    ];

    private static string[] ReadOrderRow(DbDataReader reader) =>
    [
        Convert.ToString(reader.GetValue(0)) ?? string.Empty,
        Convert.ToString(reader.GetValue(1)) ?? string.Empty,
        FormatDateValue(reader.GetValue(2)),
        reader.IsDBNull(3) ? string.Empty : Convert.ToString(reader.GetValue(3)) ?? string.Empty
    ];

    private static string[] ReadUserRow(DbDataReader reader) =>
    [
        Convert.ToString(reader.GetValue(0)) ?? string.Empty,
        reader.IsDBNull(1) ? string.Empty : Convert.ToString(reader.GetValue(1)) ?? string.Empty,
        reader.IsDBNull(2) ? string.Empty : Convert.ToString(reader.GetValue(2)) ?? string.Empty
    ];

    private static string FormatDateValue(object value) =>
        value switch
        {
            DateTime dt => dt.ToString("yyyy-MM-dd"),
            DateTimeOffset dto => dto.UtcDateTime.ToString("yyyy-MM-dd"),
            _ => Convert.ToString(value) ?? string.Empty
        };

    private Task<bool> ImportRowAsync(string[] values, ImportConfiguration configuration, ImportEntityType entityType, CancellationToken cancellationToken) =>
        entityType switch
        {
            ImportEntityType.Patients => _importer.ImportPatientRowAsync(values, configuration, cancellationToken),
            ImportEntityType.MedicalRecords => _importer.ImportMedicalRecordRowAsync(values, cancellationToken),
            ImportEntityType.Appointments => _importer.ImportAppointmentRowAsync(values, cancellationToken),
            ImportEntityType.Laboratory => _importer.ImportLabOrderRowAsync(values, cancellationToken),
            ImportEntityType.Imaging => _importer.ImportImagingOrderRowAsync(values, cancellationToken),
            _ => Task.FromResult(false)
        };
}
