using OS.Application.Interfaces;

namespace OS.Infrastructure.Services.Migration;

public enum MigrationSqlDialect
{
    PostgreSql,
    SqlServer,
    MySql
}

public static class MigrationQueryBuilder
{
    public static string BuildSelect(MigrationDatabaseProfile profile, MigrationSqlDialect dialect)
    {
        var columns = string.Join(", ", profile.SourceColumns.Select(c => MigrationSqlIdentifier.Quote(c, dialect)));
        var table = MigrationSqlIdentifier.Quote(profile.SourceTable, dialect);
        return $"SELECT {columns} FROM {table}";
    }

    public static MigrationDatabaseProfile Resolve(
        IMigrationProfileCatalog catalog,
        ImportConfiguration configuration)
    {
        if (!string.IsNullOrWhiteSpace(configuration.MigrationProfileId))
        {
            var selected = catalog.GetProfile(configuration.MigrationProfileId);
            if (selected is not null)
                return selected;
        }

        return catalog.GetDefaultProfile(configuration.EntityType);
    }
}
