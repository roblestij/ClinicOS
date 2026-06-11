using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Enums;
using OS.Infrastructure.Data;
using OS.Infrastructure.Services.Migration;
using Xunit;

namespace OS.Tests;

public class Phase11MigrationTests
{
    [Fact]
    public async Task Csv_Import_Persists_Traceability_And_Integrity_Hash()
    {
        await using var context = CreateContext();
        var audit = new MigrationTestFactory.TestAudit();
        var import = MigrationTestFactory.CreateImportService(context, audit);
        var userId = Guid.NewGuid();

        var path = Path.Combine(Path.GetTempPath(), $"patients_{Guid.NewGuid():N}.csv");
        await File.WriteAllTextAsync(path, "first,last,dob,cedula\nAna,Lopez,1990-01-01,ABC123");

        var result = await import.ImportFromCsvAsync(path, new ImportConfiguration
        {
            EntityType = ImportEntityType.Patients,
            UserId = userId,
            ValidateBeforeImport = true,
            EncryptSensitiveData = true,
            ArchiveSourceArtifact = false
        });

        Assert.True(result.Success);
        Assert.False(string.IsNullOrWhiteSpace(result.SourceIntegrityHash));
        Assert.NotNull(result.JobId);

        var jobs = await context.MigrationJobRuns.ToListAsync();
        Assert.Single(jobs);
        Assert.Equal(result.SourceIntegrityHash, jobs[0].SourceIntegrityHash);

        var patient = await context.Patients.SingleAsync();
        Assert.StartsWith("enc:", patient.Cedula);

        File.Delete(path);
    }


    [Fact]
    public async Task ValidateDatabaseConnection_Fails_For_Invalid_Server()
    {
        await using var context = CreateContext();
        var import = MigrationTestFactory.CreateImportService(context, new MigrationTestFactory.TestAudit());

        var validation = await import.ValidateDatabaseConnectionAsync(
            MigrationDatabaseSourceKind.PostgreSql,
            "Host=invalid.local;Database=x;Username=x;Password=x");

        Assert.False(validation.IsValid);
        Assert.NotEmpty(validation.Errors);
    }

    [Fact]
    public async Task MigrationArtifactStore_Compresses_Source_File()
    {
        var store = MigrationTestFactory.CreateArtifactStore();
        var source = Path.Combine(Path.GetTempPath(), $"artifact_{Guid.NewGuid():N}.csv");
        await File.WriteAllTextAsync(source, "sample,data");

        var jobId = Guid.NewGuid();
        var (path, compressed, encrypted) = await store.ArchiveFileAsync(source, jobId);

        Assert.True(compressed);
        Assert.True(encrypted);
        Assert.True(File.Exists(path));

        File.Delete(source);
        File.Delete(path);
    }

    private static ClinicDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ClinicDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new ClinicDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}
