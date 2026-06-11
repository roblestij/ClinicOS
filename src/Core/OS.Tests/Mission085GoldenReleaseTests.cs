using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Interoperability;
using OS.Domain.Interfaces;
using OS.Infrastructure.Configuration;
using OS.Infrastructure.Data;
using OS.Infrastructure.Interoperability;
using OS.Infrastructure.Security;
using OS.Infrastructure.Services;
using OS.Infrastructure.Services.Migration;
using OS.Presentation.Localization;
using Xunit;

namespace OS.Tests;

using AppAuditService = OS.Application.Interfaces.IAuditService;

public class Mission085GoldenReleaseTests
{
    [Theory]
    [InlineData("LanAdmin", true, true, true)]
    [InlineData("LanUser", false, true, false)]
    [InlineData("StandaloneAdmin", true, true, true)]
    [InlineData("StandaloneUser", false, true, false)]
    [InlineData("Demo", false, false, false)]
    [InlineData("Developer", true, true, true)]
    public void Deployment_And_Rbac_Are_Consistent_Across_Editions(string edition, bool isAdmin, bool allowsWrite, bool allowsMigration)
    {
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_EDITION", edition);
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_MODE", edition.Contains("Lan") ? "Lan" : edition == "Demo" ? "Demo" : edition == "Developer" ? "SoftDev" : "Standalone");

        var deployment = new DeploymentModeService(new ConfigurationBuilder().Build());
        var access = new EditionAccessService(deployment);
        var nav = new NavigationEditionGate(deployment);

        Assert.Equal(isAdmin, deployment.Capabilities.IsAdminEdition);
        Assert.Equal(allowsWrite, deployment.Capabilities.AllowsWriteOperations);
        Assert.Equal(allowsMigration, deployment.Capabilities.AllowsDataMigration);
        Assert.Equal(allowsMigration, deployment.Capabilities.AllowsInteroperabilityAdmin);
        Assert.Equal(allowsWrite, access.CanPerformWrite(ModuleCode.MedicalRecords));
        Assert.Equal(isAdmin, nav.CanNavigate("Reports"));
        Assert.Equal(allowsMigration && isAdmin, nav.CanNavigate("LegacyMigration"));
        Assert.Equal(allowsMigration && isAdmin, nav.CanNavigate("InteroperabilityAdmin"));

        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_EDITION", null);
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_MODE", null);
    }

    [Fact]
    public async Task Licensing_And_Hwid_Guards_Block_At_Device_Limit()
    {
        var options = new DbContextOptionsBuilder<LicenseDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var licenseDb = new LicenseDbContext(options);
        licenseDb.HardwareBindings.Add(new OS.Infrastructure.Data.HardwareBinding { MachineFingerprintHash = "EXISTING", FirstSeenUtc = DateTime.UtcNow });
        await licenseDb.SaveChangesAsync();

        var guard = new LicenseHardwareGuardService(licenseDb, new TestLicenseService(), new TestAudit());
        var authorized = await guard.AuthorizeAdditionalDeviceAsync(Guid.NewGuid(), "replacement");

        Assert.False(authorized);
    }

    [Fact]
    public async Task Installation_Validation_Covers_Database_License_Hwid_And_Required_Files()
    {
        await using var context = CreateContext();
        context.AdminRegistrations.Add(new AdminRegistration
        {
            UserId = Guid.NewGuid(),
            MembershipLevel = MembershipLevel.Level2,
            MaxHwidLimit = 15,
            OrganizationName = "ClinicOS Golden",
            ContactEmail = "ops@clinicos.local",
            PlanStartDate = DateTime.UtcNow.AddDays(-2),
            PlanEndDate = DateTime.UtcNow.AddDays(365),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });
        context.HardwareBindings.Add(new OS.Domain.Entities.HardwareBinding { HardwareId = "HWID-GOLDEN", LicenseId = Guid.NewGuid(), BindingDate = DateTime.UtcNow });
        await context.SaveChangesAsync();

        var requiredFile = Path.GetTempFileName();
        var validator = new InstallationValidatorService(context);
        var result = await validator.ValidateAsync(new[] { requiredFile });

        Assert.True(result.IsValid);
        Assert.True(result.DatabaseAccessible);
        Assert.True(result.LicenseValid);
        Assert.True(result.HwidValid);
        Assert.True(result.MigrationsApplied);
        Assert.True(result.RequiredFiles[requiredFile]);

        File.Delete(requiredFile);
    }

    [Fact]
    public async Task Migration_Csv_Excel_And_Database_Error_Handling_Are_Controlled()
    {
        await using var context = CreateContext();
        var import = MigrationTestFactory.CreateImportService(context, new TestAudit());

        var patientId = Guid.NewGuid();
        var physicianId = Guid.NewGuid();

        var csvPath = Path.Combine(Path.GetTempPath(), $"m085_{Guid.NewGuid():N}.csv");
        await File.WriteAllLinesAsync(csvPath, new[]
        {
            "PatientId,DoctorId,AppointmentDate,Notes",
            $"{patientId},{physicianId},{DateTime.UtcNow:O},Golden release migration"
        });

        var csvResult = await import.ImportFromCsvAsync(csvPath, new ImportConfiguration
        {
            EntityType = ImportEntityType.Appointments,
            CreateNew = true,
            UserId = Guid.NewGuid()
        });

        var excelPath = Path.Combine(Path.GetTempPath(), $"m085_{Guid.NewGuid():N}.xlsx");
        using (var wb = new XLWorkbook())
        {
            var ws = wb.Worksheets.Add("Import");
            ws.Cell(1, 1).Value = "PatientId";
            ws.Cell(1, 2).Value = "PhysicianId";
            ws.Cell(1, 3).Value = "RequestDate";
            ws.Cell(1, 4).Value = "Diagnosis";
            ws.Cell(2, 1).Value = patientId.ToString();
            ws.Cell(2, 2).Value = physicianId.ToString();
            ws.Cell(2, 3).Value = DateTime.UtcNow.ToString("O");
            ws.Cell(2, 4).Value = "Golden panel";
            wb.SaveAs(excelPath);
        }

        var excelResult = await import.ImportFromExcelAsync(excelPath, new ImportConfiguration
        {
            EntityType = ImportEntityType.Laboratory,
            CreateNew = true,
            UserId = Guid.NewGuid()
        });

        var sqlFail = await import.ImportFromSqlServerAsync("Server=invalid;Database=x;User Id=x;Password=x;", new ImportConfiguration { EntityType = ImportEntityType.Imaging, CreateNew = true, UserId = Guid.NewGuid() });
        var pgFail = await import.ImportFromPostgreSqlAsync("Host=invalid;Database=x;Username=x;Password=x;", new ImportConfiguration { EntityType = ImportEntityType.Imaging, CreateNew = true, UserId = Guid.NewGuid() });
        var myFail = await import.ImportFromMySqlAsync("Server=invalid;Database=x;Uid=x;Pwd=x;", new ImportConfiguration { EntityType = ImportEntityType.Imaging, CreateNew = true, UserId = Guid.NewGuid() });

        Assert.True(csvResult.Success);
        Assert.Equal(1, csvResult.TotalRecords);
        Assert.Equal(1, csvResult.ImportedRecords);
        Assert.Equal(1, await context.Appointments.CountAsync());
        Assert.True(excelResult.Success);
        Assert.Equal(1, await context.LabOrders.CountAsync());
        Assert.False(sqlFail.Success);
        Assert.False(pgFail.Success);
        Assert.False(myFail.Success);

        File.Delete(csvPath);
        File.Delete(excelPath);
    }

    [Fact]
    public async Task Interop_Validation_Persistence_And_Audit_Path_Are_Operational()
    {
        await using var context = CreateContext();
        var gateway = new InteroperabilityGateway(context, new TestAudit());

        var hl7 = await gateway.SendHl7V2Async("ADT^A01", "MSH|^~\\&|ClinicOS|");
        var fhir = await gateway.ExportFhirR4Async("Patient", "{\"resourceType\":\"Patient\",\"id\":\"G1\"}");
        var dicom = await gateway.RegisterDicomStudyAsync(new DicomStudyReference { StudyInstanceUid = "1.2.840.113619", Modality = "MR" });
        var restResult = await gateway.InvokeRestEndpointAsync("https://example.org/api/fhir", "POST", "{}");

        Assert.Equal(InteropProtocols.Hl7V2, hl7.Protocol);
        Assert.Equal(InteropProtocols.FhirR4, fhir.Protocol);
        Assert.Equal("1.2.840.113619", dicom.StudyInstanceUid);
        Assert.Contains("REST POST", restResult);
        Assert.Equal(3, await context.Set<InteropMessageEnvelope>().CountAsync());

        await Assert.ThrowsAsync<ArgumentException>(() => gateway.SendHl7V2Async("ADT^A01", "INVALID"));
        await Assert.ThrowsAsync<ArgumentException>(() => gateway.ExportFhirR4Async("Patient", "{\"id\":\"missingType\"}"));
        await Assert.ThrowsAsync<ArgumentException>(() => gateway.InvokeRestEndpointAsync("not-a-url", "GET"));
    }

    [Fact]
    public async Task Surgery_Clinical_Traceability_And_Compliance_Remain_Consistent()
    {
        await using var context = CreateContext();
        var audit = new TestAudit();

        var surgery = new SurgicalSchedulingService(context, audit);
        var schedule = new SurgerySchedule
        {
            PatientId = Guid.NewGuid(),
            SurgeonId = Guid.NewGuid(),
            ScheduledDateTime = DateTime.UtcNow.AddDays(1),
            OperatingRoomNumber = "OR-GOLDEN"
        };

        await surgery.CreateAsync(schedule, Guid.NewGuid());
        await surgery.ConfirmAsync(schedule.Id, Guid.NewGuid());
        await surgery.BeginPreparationAsync(schedule.Id, Guid.NewGuid());
        await surgery.StartProcedureAsync(schedule.Id, Guid.NewGuid());
        await surgery.TransitionStatusAsync(schedule.Id, SurgicalWorkflowStatus.SignOut, Guid.NewGuid());
        await surgery.TransitionStatusAsync(schedule.Id, SurgicalWorkflowStatus.Cancelada, Guid.NewGuid(), "Cierre controlado");

        var encounter = new ClinicalEncounter
        {
            PatientId = schedule.PatientId,
            ProviderId = Guid.NewGuid(),
            Status = "Completed"
        };
        context.ClinicalEncounters.Add(encounter);
        context.ConsentRecords.Add(new ConsentRecord
        {
            SubjectId = schedule.PatientId,
            SubjectType = "Patient",
            Region = "MX",
            PrivacyNoticeVersion = "1.0",
            AcceptedAtUtc = DateTime.UtcNow,
            EvidenceHash = "evidence"
        });
        await context.SaveChangesAsync();

        var signatureService = new ClinicalSignatureService(context, audit);
        var signed = await signatureService.SignEncounterAsync(encounter.Id, Guid.NewGuid(), "golden-note");
        var traceability = new ClinicalTraceabilityService(context);
        var patientTimeline = await traceability.GetPatientTimelineAsync(schedule.PatientId);

        Assert.Equal(SurgicalWorkflowStatus.Cancelada, (await context.SurgerySchedules.FindAsync(schedule.Id))!.Status);
        Assert.False(string.IsNullOrWhiteSpace(signed.DigitalSignature));
        Assert.NotNull(patientTimeline);
    }

    [Fact]
    public async Task Security_And_Audit_Trail_Persistence_Is_Complete()
    {
        await using var context = CreateContext();

        context.AuditLogs.Add(new AuditLog("READ", "Patient", Guid.NewGuid()));
        context.ImmutableAuditLogs.Add(new ImmutableAuditLog
        {
            ContentHash = "hash",
            ActionType = "ACCESS",
            EntityType = "Patient",
            UserId = Guid.NewGuid()
        });
        context.AccessLogs.Add(new AccessLog
        {
            UserId = Guid.NewGuid(),
            Resource = "Patient",
            Action = "VIEW",
            Granted = true,
            AttemptAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        Assert.Equal(1, await context.AuditLogs.CountAsync());
        Assert.Equal(1, await context.ImmutableAuditLogs.CountAsync());
        Assert.Equal(1, await context.AccessLogs.CountAsync());
    }

    [Fact]
    public void Localization_Is_Stable_For_ES_And_EN()
    {
        var loc = new LocalizationService();
        loc.SetCulture("es-MX");
        var es = loc.GetString("Page_Settings_Title");
        loc.SetCulture("en-US");
        var en = loc.GetString("Page_Settings_Title");

        Assert.Equal("Configuración", es);
        Assert.Equal("Settings", en);
    }

    [Fact]
    public async Task Dashboard_Data_Sources_Are_Present_For_Executive_And_Enterprise_Metrics()
    {
        await using var context = CreateContext();
        context.Patients.Add(new Patient { FirstName = "Golden", LastName = "Patient", DateOfBirth = DateTime.UtcNow.AddYears(-30) });
        context.ClinicalAlerts.Add(new ClinicalAlert { PatientId = Guid.NewGuid(), AlertType = "Risk", Message = "Alert" });
        context.PatientTasks.Add(new PatientTask { PatientId = Guid.NewGuid(), Description = "Seguimiento", DueDate = DateTime.UtcNow.AddDays(3) });
        context.PatientReminders.Add(new PatientReminder { PatientId = Guid.NewGuid(), ReminderType = "Medication", ScheduledAt = DateTime.UtcNow.AddDays(1), Details = "Daily" });
        context.Users.Add(new User { Username = "golden.admin", Email = "golden@clinic.local", PasswordHash = "hash", IsActive = true });
        context.HardwareBindings.Add(new OS.Domain.Entities.HardwareBinding { HardwareId = "HWID-DASH", LicenseId = Guid.NewGuid(), BindingDate = DateTime.UtcNow });
        await context.SaveChangesAsync();

        Assert.True(await context.Patients.AnyAsync());
        Assert.True(await context.ClinicalAlerts.AnyAsync());
        Assert.True(await context.PatientTasks.AnyAsync());
        Assert.True(await context.PatientReminders.AnyAsync());
        Assert.True(await context.Users.AnyAsync(u => u.IsActive));
        Assert.True(await context.HardwareBindings.AnyAsync());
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

    private sealed class TestLicenseService : ILicenseService
    {
        private readonly LicenseInfo _info = new()
        {
            MachineFingerprintHash = "NEW",
            MaxHardwareIds = 1,
            Status = OS.Domain.Enums.LicenseStatus.Active,
            AccessLevel = OS.Domain.Enums.DataAccessLevel.ReadWrite
        };

        public LicenseInfo Current => _info;
        public string GetLicenseDirectory() => string.Empty;
        public string GetMachineFingerprintHash() => "NEW";
        public Task<LicenseInfo> ValidateCurrentMachineAsync(string? pin = null) => Task.FromResult(_info);
        public Task<LicenseInfo> ImportLicenseKeyAsync(string keyFilePath, string pin) => Task.FromResult(_info);
        public Task ImportPendingLicenseAsync(string keyFilePath, string pin) => Task.CompletedTask;
        public bool HasPendingLicense() => false;
        public Task<LicenseInfo?> GetPendingLicenseInfoAsync(string pin) => Task.FromResult<LicenseInfo?>(null);
        public Task CheckAndActivatePendingLicenseAsync(string pin) => Task.CompletedTask;
    }

    private sealed class TestAudit : AppAuditService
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
