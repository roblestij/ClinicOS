using System.Text.Json;
using OS.Application.Interfaces;

namespace OS.Infrastructure.Services.Migration;

public sealed class MigrationProfileCatalog : IMigrationProfileCatalog
{
    private readonly Dictionary<string, MigrationDatabaseProfile> _profilesById;
    private readonly Dictionary<ImportEntityType, MigrationDatabaseProfile> _defaultByEntity;

    public MigrationProfileCatalog()
    {
        var profiles = new List<MigrationDatabaseProfile>();
        profiles.AddRange(LoadEmbeddedProfiles());
        profiles.AddRange(LoadExternalProfiles());

        _profilesById = profiles
            .GroupBy(p => p.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        _defaultByEntity = profiles
            .Where(p => p.Id.EndsWith("_default", StringComparison.OrdinalIgnoreCase))
            .GroupBy(p => p.EntityType)
            .ToDictionary(g => g.Key, g => g.First());
    }

    public IReadOnlyList<MigrationProfileDescriptor> GetProfiles(ImportEntityType? entityType = null)
    {
        IEnumerable<MigrationDatabaseProfile> query = _profilesById.Values;
        if (entityType.HasValue)
            query = query.Where(p => p.EntityType == entityType.Value);

        return query
            .OrderBy(p => p.EntityType)
            .ThenBy(p => p.DisplayName)
            .Select(p => new MigrationProfileDescriptor
            {
                Id = p.Id,
                DisplayName = p.DisplayName,
                EntityType = p.EntityType,
                IsBuiltIn = p.Id.EndsWith("_default", StringComparison.OrdinalIgnoreCase)
                    || p.Id.Contains("_builtin", StringComparison.OrdinalIgnoreCase)
            })
            .ToList();
    }

    public MigrationDatabaseProfile? GetProfile(string profileId)
    {
        if (string.IsNullOrWhiteSpace(profileId))
            return null;

        return _profilesById.TryGetValue(profileId.Trim(), out var profile) ? profile : null;
    }

    public MigrationDatabaseProfile GetDefaultProfile(ImportEntityType entityType)
    {
        if (_defaultByEntity.TryGetValue(entityType, out var profile))
            return profile;

        throw new InvalidOperationException($"No default migration profile for {entityType}.");
    }

    private static IEnumerable<MigrationDatabaseProfile> LoadEmbeddedProfiles() =>
    [
        Profile("patients_default", "Pacientes (estándar)", ImportEntityType.Patients, "patients",
            "first_name", "last_name", "date_of_birth", "cedula"),
        Profile("patients_mx_legacy_builtin", "Pacientes MX (nombres alternos)", ImportEntityType.Patients, "pacientes",
            "nombre", "apellido_paterno", "fecha_nacimiento", "curp"),
        Profile("patients_en_legacy_builtin", "Patients EN (alt columns)", ImportEntityType.Patients, "Patients",
            "FirstName", "LastName", "DateOfBirth", "MedicalRecordNumber"),
        Profile("medical_records_default", "Expedientes (estándar)", ImportEntityType.MedicalRecords, "medical_records",
            "patient_id", "doctor_id", "diagnosis", "notes", "date"),
        Profile("medical_records_mx_builtin", "Expedientes MX", ImportEntityType.MedicalRecords, "expedientes",
            "id_paciente", "id_medico", "diagnostico", "notas", "fecha"),
        Profile("appointments_default", "Citas (estándar)", ImportEntityType.Appointments, "appointments",
            "patient_id", "doctor_id", "appointment_date", "notes"),
        Profile("appointments_mx_builtin", "Citas MX", ImportEntityType.Appointments, "citas",
            "paciente_id", "medico_id", "fecha_cita", "notas"),
        Profile("laboratory_default", "Laboratorio (estándar)", ImportEntityType.Laboratory, "lab_orders",
            "patient_id", "requesting_physician_id", "request_date", "clinical_diagnosis"),
        Profile("laboratory_mx_builtin", "Laboratorio MX", ImportEntityType.Laboratory, "ordenes_laboratorio",
            "paciente_id", "medico_solicitante_id", "fecha_solicitud", "diagnostico_clinico"),
        Profile("imaging_default", "Imagenología (estándar)", ImportEntityType.Imaging, "imaging_orders",
            "patient_id", "requesting_physician_id", "request_date", "clinical_indication"),
        Profile("imaging_mx_builtin", "Imagenología MX", ImportEntityType.Imaging, "ordenes_imagen",
            "paciente_id", "medico_solicitante_id", "fecha_solicitud", "indicacion_clinica"),
        Profile("users_default", "Usuarios (estándar)", ImportEntityType.Users, "users", "id", "username", "email")
    ];

    private static IEnumerable<MigrationDatabaseProfile> LoadExternalProfiles()
    {
        var results = new List<MigrationDatabaseProfile>();
        var directories = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "migration-profiles"),
            Path.Combine(AppContext.BaseDirectory, "assets", "migration-profiles")
        };

        foreach (var directory in directories.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!Directory.Exists(directory))
                continue;

            foreach (var file in Directory.EnumerateFiles(directory, "*.json"))
            {
                try
                {
                    var json = File.ReadAllText(file);
                    var dto = JsonSerializer.Deserialize<MigrationProfileFileDto>(json, JsonOptions);
                    if (dto is null)
                        continue;

                    var profile = FromDto(dto);
                    if (profile is not null)
                        results.Add(profile);
                }
                catch
                {
                    // Skip invalid custom profile files.
                }
            }
        }

        return results;
    }

    private static MigrationDatabaseProfile Profile(
        string id,
        string displayName,
        ImportEntityType entityType,
        string table,
        params string[] columns) =>
        new()
        {
            Id = id,
            DisplayName = displayName,
            EntityType = entityType,
            SourceTable = table,
            SourceColumns = columns
        };

    private static MigrationDatabaseProfile? FromDto(MigrationProfileFileDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Id)
            || string.IsNullOrWhiteSpace(dto.SourceTable)
            || dto.SourceColumns is null
            || dto.SourceColumns.Count == 0
            || !Enum.TryParse<ImportEntityType>(dto.EntityType, true, out var entityType))
        {
            return null;
        }

        if (!MigrationSqlIdentifier.IsValid(dto.SourceTable)
            || dto.SourceColumns.Any(c => !MigrationSqlIdentifier.IsValid(c)))
        {
            return null;
        }

        return new MigrationDatabaseProfile
        {
            Id = dto.Id.Trim(),
            DisplayName = string.IsNullOrWhiteSpace(dto.DisplayName) ? dto.Id : dto.DisplayName.Trim(),
            EntityType = entityType,
            SourceTable = dto.SourceTable.Trim(),
            SourceColumns = dto.SourceColumns.Select(c => c.Trim()).ToArray()
        };
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private sealed class MigrationProfileFileDto
    {
        public string Id { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public string SourceTable { get; set; } = string.Empty;
        public List<string> SourceColumns { get; set; } = new();
    }
}

internal static class MigrationSqlIdentifier
{
    public static bool IsValid(string identifier) =>
        !string.IsNullOrWhiteSpace(identifier)
        && identifier.All(c => char.IsLetterOrDigit(c) || c == '_');

    public static string Quote(string identifier, MigrationSqlDialect dialect)
    {
        if (!IsValid(identifier))
            throw new InvalidOperationException($"Invalid SQL identifier: {identifier}");

        return dialect switch
        {
            MigrationSqlDialect.SqlServer => $"[{identifier}]",
            MigrationSqlDialect.MySql => $"`{identifier}`",
            MigrationSqlDialect.PostgreSql => $"\"{identifier}\"",
            _ => $"\"{identifier}\""
        };
    }
}
