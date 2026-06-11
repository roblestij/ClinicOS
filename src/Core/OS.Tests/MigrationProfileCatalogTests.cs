using OS.Application.Interfaces;
using OS.Infrastructure.Services.Migration;
using Xunit;

namespace OS.Tests;

public class MigrationProfileCatalogTests
{
    [Fact]
    public void Catalog_Contains_Default_And_Alternate_Patient_Profiles()
    {
        var catalog = new MigrationProfileCatalog();
        var profiles = catalog.GetProfiles(ImportEntityType.Patients);

        Assert.Contains(profiles, p => p.Id == "patients_default");
        Assert.Contains(profiles, p => p.Id == "patients_mx_legacy_builtin");
    }

    [Theory]
    [InlineData(MigrationSqlDialect.PostgreSql, "SELECT \"first_name\" FROM \"patients\"")]
    [InlineData(MigrationSqlDialect.SqlServer, "SELECT [first_name] FROM [patients]")]
    [InlineData(MigrationSqlDialect.MySql, "SELECT `first_name` FROM `patients`")]
    public void QueryBuilder_Quotes_Identifiers_Per_Dialect(MigrationSqlDialect dialect, string expectedSql)
    {
        var profile = new MigrationDatabaseProfile
        {
            Id = "test",
            DisplayName = "test",
            EntityType = ImportEntityType.Patients,
            SourceTable = "patients",
            SourceColumns = new[] { "first_name" }
        };

        var sql = MigrationQueryBuilder.BuildSelect(profile, dialect);
        Assert.Equal(expectedSql, sql);
    }

    [Fact]
    public void Resolve_Uses_ProfileId_When_Configured()
    {
        var catalog = new MigrationProfileCatalog();
        var configuration = new ImportConfiguration
        {
            EntityType = ImportEntityType.Patients,
            MigrationProfileId = "patients_mx_legacy_builtin"
        };

        var profile = MigrationQueryBuilder.Resolve(catalog, configuration);
        Assert.Equal("pacientes", profile.SourceTable);
        Assert.Equal("nombre", profile.SourceColumns[0]);
    }
}
