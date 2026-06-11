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

public class Mission08ReleaseCandidateTests
{
    [Theory]
    [InlineData("LanAdmin", true, true, true, true)]
    [InlineData("LanUser", false, true, true, false)]
    [InlineData("StandaloneAdmin", true, true, true, true)]
    [InlineData("StandaloneUser", false, true, true, false)]
    [InlineData("Demo", false, false, true, false)]
    [InlineData("Developer", true, true, true, true)]
    public void Deployment_Editions_Enforce_Capabilities(string edition, bool admin, bool write, bool clinical, bool migration)
    {
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_EDITION", edition);
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_MODE", edition.Contains("Lan") ? "Lan" : edition == "Demo" ? "Demo" : edition == "Developer" ? "SoftDev" : "Standalone");

        var service = new DeploymentModeService(new ConfigurationBuilder().Build());
        var gate = new NavigationEditionGate(service);

        Assert.Equal(admin, service.Capabilities.IsAdminEdition);
        Assert.Equal(write, service.Capabilities.AllowsWriteOperations);
        Assert.Equal(clinical, service.Capabilities.AllowsClinicalOperations);
        Assert.Equal(migration, service.Capabilities.AllowsDataMigration);
        Assert.Equal(admin, gate.CanNavigate("Reports"));
        Assert.Equal(clinical || admin, gate.CanNavigate("PatientChart"));

        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_EDITION", null);
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_MODE", null);
    }

    [Fact]
    public async Task InstallationValidator_Validates_Clean_Install_And_Update_Prerequisites()
    {
        await using var context = CreateContext();
        context.AdminRegistrations.Add(new AdminRegistration
        {
            UserId = Guid.NewGuid(),
            MembershipLevel = MembershipLevel.Level1,
            MaxHwidLimit = 3,
            OrganizationName = "ClinicOS",
            ContactEmail = "admin@clinicos.local",
            PlanStartDate = DateTime.UtcNow.AddDays(-1),
            PlanEndDate = DateTime.UtcNow.AddDays(30),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });
        context.HardwareBindings.Add(new OS.Domain.Entities.HardwareBinding { HardwareId = "RC2-HWID", LicenseId = Guid.NewGuid(), BindingDate = DateTime.UtcNow });
        await context.SaveChangesAsync();

        var tempFile = Path.GetTempFileName();
        var validator = new InstallationValidatorService(context);
        var result = await validator.ValidateAsync(new[] { tempFile });

        Assert.True(result.IsValid);
        Assert.True(result.DatabaseAccessible);
        Assert.True(result.LicenseValid);
        Assert.True(result.HwidValid);
        Assert.True(result.MigrationsApplied);
        Assert.True(result.RequiredFiles[tempFile]);

        File.Delete(tempFile);
    }

    [Fact]
    public async Task Import_Csv_And_Excel_Preserve_Source_Destination_Counts()
    {
        await using var context = CreateContext();
        var import = MigrationTestFactory.CreateImportService(context, new TestAudit());
        var patientId = Guid.NewGuid();
        var doctorId = Guid.NewGuid();

        var csvPath = Path.Combine(Path.GetTempPath(), $"m08_csv_{Guid.NewGuid():N}.csv");
        await File.WriteAllLinesAsync(csvPath, new[]
        {
            "PatientId,DoctorId,AppointmentDate,Notes",
            $"{patientId},{doctorId},{DateTime.UtcNow:O},Control general"
        });

        var csvResult = await import.ImportFromCsvAsync(csvPath, new ImportConfiguration
        {
            EntityType = ImportEntityType.Appointments,
            CreateNew = true,
            UserId = Guid.NewGuid()
        });

        var xlsxPath = Path.Combine(Path.GetTempPath(), $"m08_excel_{Guid.NewGuid():N}.xlsx");
        using (var wb = new XLWorkbook())
        {
            var ws = wb.Worksheets.Add("Import");
            ws.Cell(1, 1).Value = "PatientId";
            ws.Cell(1, 2).Value = "PhysicianId";
            ws.Cell(1, 3).Value = "RequestDate";
            ws.Cell(1, 4).Value = "Diagnosis";
            ws.Cell(2, 1).Value = patientId.ToString();
            ws.Cell(2, 2).Value = doctorId.ToString();
            ws.Cell(2, 3).Value = DateTime.UtcNow.ToString("O");
            ws.Cell(2, 4).Value = "Panel básico";
            wb.SaveAs(xlsxPath);
        }

        var excelResult = await import.ImportFromExcelAsync(xlsxPath, new ImportConfiguration
        {
            EntityType = ImportEntityType.Laboratory,
            CreateNew = true,
            UserId = Guid.NewGuid()
        });

        Assert.True(csvResult.Success);
        Assert.Equal(1, csvResult.TotalRecords);
        Assert.Equal(1, csvResult.ImportedRecords);
        Assert.Equal(1, await context.Appointments.CountAsync());

        Assert.True(excelResult.Success);
        Assert.Equal(1, excelResult.TotalRecords);
        Assert.Equal(1, excelResult.ImportedRecords);
        Assert.Equal(1, await context.LabOrders.CountAsync());

        File.Delete(csvPath);
        File.Delete(xlsxPath);
    }

    [Fact]
    public async Task Import_Database_Sources_Return_Controlled_Errors_For_Unreachable_Origins()
    {
        await using var context = CreateContext();
        var import = MigrationTestFactory.CreateImportService(context, new TestAudit());
        var config = new ImportConfiguration { EntityType = ImportEntityType.Imaging, CreateNew = true, UserId = Guid.NewGuid() };

        var sqlResult = await import.ImportFromSqlServerAsync("Server=invalid;Database=x;User Id=x;Password=x;", config);
        var pgResult = await import.ImportFromPostgreSqlAsync("Host=invalid;Database=x;Username=x;Password=x;", config);
        var myResult = await import.ImportFromMySqlAsync("Server=invalid;Database=x;Uid=x;Pwd=x;", config);

        Assert.False(sqlResult.Success);
        Assert.False(pgResult.Success);
        Assert.False(myResult.Success);
        Assert.NotEmpty(sqlResult.Errors);
        Assert.NotEmpty(pgResult.Errors);
        Assert.NotEmpty(myResult.Errors);
    }

    [Fact]
    public async Task InteroperabilityGateway_Validates_Payloads_And_Logs_Envelopes()
    {
        await using var context = CreateContext();
        var gateway = new InteroperabilityGateway(context, new TestAudit());

        var hl7 = await gateway.SendHl7V2Async("ADT^A01", "MSH|^~\\&|Clinic|...");
        var fhir = await gateway.ExportFhirR4Async("Patient", "{\"resourceType\":\"Patient\",\"id\":\"1\"}");
        var dicom = await gateway.RegisterDicomStudyAsync(new DicomStudyReference { StudyInstanceUid = "1.2.840.1", Modality = "CT" });
        var rest = await gateway.InvokeRestEndpointAsync("https://example.org/fhir/Patient", "GET");

        Assert.Equal(InteropProtocols.Hl7V2, hl7.Protocol);
        Assert.Equal(InteropProtocols.FhirR4, fhir.Protocol);
        Assert.Equal("1.2.840.1", dicom.StudyInstanceUid);
        Assert.Contains("REST GET", rest);
        Assert.Equal(3, await context.Set<InteropMessageEnvelope>().CountAsync());
    }

    [Fact]
    public async Task Security_Rbac_License_Hwid_And_Demo_Gates_Work()
    {
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_EDITION", "Demo");
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_MODE", "Demo");

        var deployment = new DeploymentModeService(new ConfigurationBuilder().Build());
        var access = new EditionAccessService(deployment);

        Assert.False(access.CanPerformWrite(ModuleCode.MedicalRecords));
        Assert.False(access.CanAccessModule(ModuleCode.Licensing, PermissionLevel.Write));
        Assert.True(access.CanAccessModule(ModuleCode.MedicalRecords, PermissionLevel.Read));

        var options = new DbContextOptionsBuilder<LicenseDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var licenseDb = new LicenseDbContext(options);
        licenseDb.HardwareBindings.Add(new OS.Infrastructure.Data.HardwareBinding { MachineFingerprintHash = "EXISTING", FirstSeenUtc = DateTime.UtcNow });
        await licenseDb.SaveChangesAsync();
        var guard = new LicenseHardwareGuardService(licenseDb, new TestLicenseService(), new TestAudit());
        Assert.False(await guard.AuthorizeAdditionalDeviceAsync(Guid.NewGuid(), "replacement"));

        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_EDITION", null);
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_MODE", null);
    }

    [Fact]
    public async Task Surgical_Workflow_And_Clinical_Runtime_Stay_Operational()
    {
        await using var context = CreateContext();
        var surgical = new SurgicalSchedulingService(context, new TestAudit());
        var schedule = new SurgerySchedule
        {
            PatientId = Guid.NewGuid(),
            SurgeonId = Guid.NewGuid(),
            ScheduledDateTime = DateTime.UtcNow.AddDays(1),
            OperatingRoomNumber = "OR-1"
        };

        await surgical.CreateAsync(schedule, Guid.NewGuid());
        await surgical.ConfirmAsync(schedule.Id, Guid.NewGuid());
        await surgical.BeginPreparationAsync(schedule.Id, Guid.NewGuid());
        await surgical.StartProcedureAsync(schedule.Id, Guid.NewGuid());
        await surgical.TransitionStatusAsync(schedule.Id, SurgicalWorkflowStatus.SignOut, Guid.NewGuid());
        await surgical.TransitionStatusAsync(schedule.Id, SurgicalWorkflowStatus.Cancelada, Guid.NewGuid(), "Rollback operativo");

        var encounter = new ClinicalEncounter
        {
            PatientId = Guid.NewGuid(),
            ProviderId = Guid.NewGuid(),
            Status = "Completed"
        };
        context.ClinicalEncounters.Add(encounter);
        await context.SaveChangesAsync();

        var signature = new ClinicalSignatureService(context, new TestAudit());
        var signed = await signature.SignEncounterAsync(encounter.Id, Guid.NewGuid(), "nota-clinica");

        Assert.Equal(SurgicalWorkflowStatus.Cancelada, (await context.SurgerySchedules.FindAsync(schedule.Id))!.Status);
        Assert.False(string.IsNullOrWhiteSpace(signed.DigitalSignature));
    }

    [Fact]
    public void Localization_Resources_Are_Available_In_Both_Languages()
    {
        var localization = new LocalizationService();
        localization.SetCulture("es-MX");
        var esValue = localization.GetString("Page_Settings_Title");

        localization.SetCulture("en-US");
        var enValue = localization.GetString("Page_Settings_Title");

        Assert.Equal("Configuración", esValue);
        Assert.Equal("Settings", enValue);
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
