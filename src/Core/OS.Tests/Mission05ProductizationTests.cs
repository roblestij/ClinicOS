using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Compliance;
using OS.Infrastructure.Configuration;
using OS.Infrastructure.Data;
using OS.Infrastructure.Services;
using Xunit;

namespace OS.Tests;

public class Mission05ProductizationTests
{
    [Theory]
    [InlineData("LanAdmin", true, true, true)]
    [InlineData("LanUser", false, true, false)]
    [InlineData("StandaloneAdmin", true, true, true)]
    [InlineData("StandaloneUser", false, true, false)]
    [InlineData("Demo", false, true, false)]
    [InlineData("Developer", true, true, true)]
    public void DeploymentEdition_Capabilities_Match_Product_Matrix(string edition, bool admin, bool clinicalWrite, bool licensing)
    {
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_EDITION", edition);
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_MODE", edition.Contains("Lan") ? "Lan" : edition == "Demo" ? "Demo" : edition == "Developer" ? "SoftDev" : "Standalone");

        var configuration = new ConfigurationBuilder().Build();
        var service = new DeploymentModeService(configuration);

        Assert.Equal(admin, service.Capabilities.IsAdminEdition);
        Assert.Equal(clinicalWrite, service.Capabilities.AllowsClinicalOperations);
        Assert.Equal(licensing, service.Capabilities.AllowsLicensingAdministration);
        Assert.Equal(edition == "Demo", service.Capabilities.UsesDemoDataOnly);
        Assert.Equal(edition != "Demo", service.Capabilities.AllowsWriteOperations);

        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_EDITION", null);
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_MODE", null);
    }

    [Fact]
    public async Task DataImport_Csv_Imports_Patient_Row()
    {
        await using var context = CreateContext();
        var audit = new TestAudit();
        var svc = MigrationTestFactory.CreateImportService(context, audit);
        var path = Path.Combine(Path.GetTempPath(), $"patients_{Guid.NewGuid():N}.csv");
        await File.WriteAllLinesAsync(path, new[]
        {
            "FirstName,LastName,DateOfBirth,Cedula",
            "Juan,Perez,1980-05-01,ABC123"
        });

        var result = await svc.ImportFromCsvAsync(path, new ImportConfiguration
        {
            EntityType = ImportEntityType.Patients,
            CreateNew = true,
            ValidateBeforeImport = false,
            UserId = Guid.NewGuid()
        });

        Assert.True(result.Success);
        Assert.Equal(1, result.ImportedRecords);
        Assert.True(await context.Patients.AnyAsync(p => p.Cedula == "ABC123"));
        File.Delete(path);
    }

    [Fact]
    public async Task HistoricalRetention_Applies_Logical_Separation_Without_Modifying_Source()
    {
        await using var context = CreateContext();
        var patient = new Patient
        {
            FirstName = "Old",
            LastName = "Record",
            DateOfBirth = DateTime.UtcNow.AddYears(-80),
            CreatedAt = DateTime.UtcNow.AddYears(-8)
        };
        context.Patients.Add(patient);
        await context.SaveChangesAsync();
        patient.CreatedAt = DateTime.UtcNow.AddYears(-8);
        await context.SaveChangesAsync();

        var svc = new HistoricalRetentionService(context, new TestAudit());
        var separation = await svc.ApplyLogicalSeparationAsync(7);

        Assert.Equal(1, separation.SeparatedRecords);
        var unchanged = await context.Patients.FindAsync(patient.Id);
        Assert.NotNull(unchanged);
        Assert.Equal("Old", unchanged!.FirstName);
        Assert.True(await context.HistoricalRecordSeparations.AnyAsync(s => s.EntityId == patient.Id));
    }

    [Fact]
    public async Task SurgicalScheduling_Oms_Checklist_And_Advanced_Flow()
    {
        await using var context = CreateContext();
        var svc = new SurgicalSchedulingService(context, new TestAudit());
        var schedule = new SurgerySchedule
        {
            PatientId = Guid.NewGuid(),
            SurgeonId = Guid.NewGuid(),
            ScheduledDateTime = DateTime.UtcNow.AddDays(1),
            OperatingRoomNumber = "OR3"
        };
        await svc.CreateAsync(schedule, Guid.NewGuid());
        await svc.AssignTeamMemberAsync(schedule.Id, SurgeryTeamRoles.Anesthesiologist, Guid.NewGuid(), Guid.NewGuid());
        await svc.CompleteOmsChecklistAsync(new OmsSafetyChecklist
        {
            SurgeryScheduleId = schedule.Id,
            Phase = OmsChecklistPhases.BeforeAnesthesia,
            PatientIdentityConfirmed = true,
            SiteMarked = true
        }, Guid.NewGuid());
        await svc.CompleteOmsChecklistAsync(new OmsSafetyChecklist
        {
            SurgeryScheduleId = schedule.Id,
            Phase = OmsChecklistPhases.BeforeIncision,
            TeamIntroduced = true
        }, Guid.NewGuid());
        await svc.TimeOutAsync(schedule.Id, Guid.NewGuid());
        await svc.StartProcedureAsync(schedule.Id, Guid.NewGuid());
        await svc.CompleteOmsChecklistAsync(new OmsSafetyChecklist
        {
            SurgeryScheduleId = schedule.Id,
            Phase = OmsChecklistPhases.BeforePatientLeaves,
            InstrumentSpongeNeedleCountsCorrect = true
        }, Guid.NewGuid());
        await svc.SignOutAsync(schedule.Id, Guid.NewGuid());
        await svc.CompleteAsync(schedule.Id, Guid.NewGuid());

        var reloaded = await context.SurgerySchedules.FindAsync(schedule.Id);
        Assert.Equal(SurgicalWorkflowStatus.Finalizada, reloaded!.Status);
        Assert.Equal(3, await context.OmsSafetyChecklists.CountAsync(c => c.SurgeryScheduleId == schedule.Id));
    }

    [Fact]
    public void LocalizationService_Returns_English_And_Spanish_Keys()
    {
        var es = new OS.Presentation.Localization.LocalizationService();
        es.SetCulture("es-MX");
        var en = new OS.Presentation.Localization.LocalizationService();
        en.SetCulture("en-US");

        Assert.Equal("Pacientes", es.GetString("Menu_Patients"));
        Assert.Equal("Patients", en.GetString("Menu_Patients"));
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

    private sealed class TestAudit : IAuditService
    {
        public Task LogAsync(string action, string entityType, string? entityId = null, string? oldValues = null, string? newValues = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LogAuditAsync(string userId, string action, string entityType, string? entityId, string? oldValues, string? newValues, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IEnumerable<AuditLog>> GetAuditLogsAsync(string entityType, string? entityId = null, CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<AuditLog>>(Array.Empty<AuditLog>());
        public Task LogInfoAsync(string entityType, string action, string? message = null, object? userId = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LogWarningAsync(string entityType, string action, string? message = null, object? userId = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LogErrorAsync(string entityType, string action, string? message = null, object? userId = null, Exception? exception = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LogCriticalAsync(string entityType, string action, string? message = null, object? userId = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IEnumerable<AuditLog>> GetUserAuditLogsAsync(string userId, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<AuditLog>>(Array.Empty<AuditLog>());
        public Task<IEnumerable<AuditLog>> GetRecentAuditLogsAsync(int count = 20, CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<AuditLog>>(Array.Empty<AuditLog>());
        public Task<bool> ValidateAuditLogIntegrityAsync(AuditLog auditLog) => Task.FromResult(true);
        public Task<int> PurgeOldAuditLogsAsync(int daysToKeep, CancellationToken cancellationToken = default) => Task.FromResult(0);
    }
}
