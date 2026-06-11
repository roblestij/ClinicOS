namespace OS.Application.Interfaces;

public interface IMigrationProfileCatalog
{
    IReadOnlyList<MigrationProfileDescriptor> GetProfiles(ImportEntityType? entityType = null);

    MigrationDatabaseProfile? GetProfile(string profileId);

    MigrationDatabaseProfile GetDefaultProfile(ImportEntityType entityType);
}

public sealed class MigrationProfileDescriptor
{
    public string Id { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public ImportEntityType EntityType { get; init; }
    public bool IsBuiltIn { get; init; }
}

public sealed class MigrationDatabaseProfile
{
    public string Id { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public ImportEntityType EntityType { get; init; }
    public string SourceTable { get; init; } = string.Empty;
    public IReadOnlyList<string> SourceColumns { get; init; } = Array.Empty<string>();
}
