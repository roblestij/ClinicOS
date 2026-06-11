using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Interoperability;
using OS.Domain.Terminology;
using OS.Infrastructure.Data;
using OS.Infrastructure.Interoperability;
using OS.Infrastructure.Services;
using OS.Infrastructure.Terminology;
using Xunit;

namespace OS.Tests;

public class Mission04CoreCompletionTests
{
    [Fact]
    public async Task InteroperabilityGateway_Supports_Hl7_Fhir_Dicom_Rest()
    {
        await using var context = CreateContext();
        var gateway = new InteroperabilityGateway(context, new TestAudit());

        var hl7 = await gateway.SendHl7V2Async("ORM^O01", "MSH|...", Guid.NewGuid());
        var fhir = await gateway.ExportFhirR4Async("Patient", "{\"resourceType\":\"Patient\"}", Guid.NewGuid());
        var dicom = await gateway.RegisterDicomStudyAsync(new DicomStudyReference { StudyInstanceUid = "1.2.3", Modality = "CT" });
        var rest = await gateway.InvokeRestEndpointAsync("https://example/fhir/Patient", "GET");

        Assert.Equal(InteropProtocols.Hl7V2, hl7.Protocol);
        Assert.Equal(InteropProtocols.FhirR4, fhir.Protocol);
        Assert.Equal("1.2.3", dicom.StudyInstanceUid);
        Assert.Contains("REST GET", rest);
    }

    [Fact]
    public async Task TerminologyRepository_Upsert_And_Search_Without_Hardcoded_Catalog()
    {
        await using var context = CreateContext();
        var repo = new TerminologyRepository(context, new TestAudit());

        await repo.UpsertAsync(new ClinicalTerminologyCode
        {
            System = TerminologySystem.Loinc,
            Code = "4548-4",
            Display = "Hemoglobin A1c"
        });

        var found = await repo.FindByCodeAsync(TerminologySystem.Loinc, "4548-4");
        var results = await repo.SearchAsync(TerminologySystem.Loinc, "Hemoglobin");

        Assert.NotNull(found);
        Assert.Single(results);
    }

    [Fact]
    public async Task LabOrderService_Supports_Orders_Samples_Results_Attachments_Oru()
    {
        await using var context = CreateContext();
        var gateway = new InteroperabilityGateway(context, new TestAudit());
        var svc = new LabOrderService(context, new TestAudit(), gateway);
        var patientId = Guid.NewGuid();

        var order = await svc.CreateOrderAsync(new LabOrder { PatientId = patientId, RequestingPhysicianId = Guid.NewGuid() }, Array.Empty<Guid>(), Guid.NewGuid());
        await svc.CollectSampleAsync(order.Id, Guid.NewGuid());
        await svc.AddResultAsync(new LabResult { LabOrderId = order.Id, LabTestId = Guid.NewGuid(), ParameterName = "Glucose", Value = "95", Unit = "mg/dL" }, Guid.NewGuid());
        await svc.ReceiveExternalOruAsync(order.Id, "MSH|ORU", Guid.NewGuid());

        var loaded = await svc.GetOrderAsync(order.Id);
        Assert.True(loaded!.Status is "SAMPLE_COLLECTED" or "IN_PROGRESS");
        Assert.NotEmpty(loaded.LabResults);
        Assert.NotEmpty(loaded.Attachments);
    }

    [Fact]
    public async Task ImagingOrderService_Supports_Studies_Reports_Dicom()
    {
        await using var context = CreateContext();
        var gateway = new InteroperabilityGateway(context, new TestAudit());
        var svc = new ImagingOrderService(context, new TestAudit(), gateway);
        var patientId = Guid.NewGuid();

        var order = await svc.CreateOrderAsync(new ImagingOrder { PatientId = patientId, RequestingPhysicianId = Guid.NewGuid() }, Array.Empty<Guid>(), Guid.NewGuid());
        await svc.ScheduleStudyAsync(order.Id, DateTime.UtcNow.AddDays(1), Guid.NewGuid());
        await svc.AddReportAsync(new ImagingResult { ImagingOrderId = order.Id, ImagingStudyId = Guid.NewGuid(), Findings = "Normal", Conclusions = "No acute findings" }, Guid.NewGuid());
        await svc.LinkDicomReferenceAsync(new ImagingDicomReference { ImagingOrderId = order.Id, StudyInstanceUid = "1.2.840", Modality = "CR" }, Guid.NewGuid());

        var loaded = await svc.GetOrderAsync(order.Id);
        Assert.Equal("COMPLETED", loaded!.Status);
        Assert.NotEmpty(loaded.ImagingResults);
        Assert.True(await context.Set<DicomStudyReference>().AnyAsync(d => d.StudyInstanceUid == "1.2.840"));
    }

    [Fact]
    public async Task SurgicalScheduling_Supports_Workflow_States_And_Shared_Agenda()
    {
        await using var context = CreateContext();
        var svc = new SurgicalSchedulingService(context, new TestAudit());
        var schedule = new SurgerySchedule
        {
            PatientId = Guid.NewGuid(),
            SurgeonId = Guid.NewGuid(),
            ScheduledDateTime = DateTime.UtcNow.AddDays(2),
            OperatingRoomNumber = "OR2"
        };
        await svc.CreateAsync(schedule, Guid.NewGuid());
        await svc.ConfirmAsync(schedule.Id, Guid.NewGuid());
        await svc.BeginPreparationAsync(schedule.Id, Guid.NewGuid());
        await svc.StartProcedureAsync(schedule.Id, Guid.NewGuid());
        await svc.CompleteAsync(schedule.Id, Guid.NewGuid());

        var reloaded = await context.SurgerySchedules.FindAsync(schedule.Id);
        Assert.Equal(SurgicalWorkflowStatus.Finalizada, reloaded!.Status);

        var agenda = await svc.GetSharedAgendaAsync(DateTime.UtcNow, DateTime.UtcNow.AddDays(7));
        Assert.Empty(agenda);
    }

    [Fact]
    public async Task PatientTimeline_Unifies_Clinical_Events()
    {
        await using var context = CreateContext();
        var patientId = Guid.NewGuid();
        await context.Patients.AddAsync(new Patient { Id = patientId, FirstName = "Test", LastName = "Patient", DateOfBirth = DateTime.UtcNow.AddYears(-30) });
        var encounter = new ClinicalEncounter { Id = Guid.NewGuid(), PatientId = patientId, ProviderId = Guid.NewGuid(), ChiefComplaint = "Checkup" };
        encounter.Diagnoses.Add("Hypertension");
        encounter.Prescriptions.Add("Losartan");
        await context.ClinicalEncounters.AddAsync(encounter);
        await context.SaveChangesAsync();

        var timeline = new PatientTimelineService(context);
        var events = await timeline.GetUnifiedTimelineAsync(patientId);

        Assert.Contains(events, e => e.EventType == "Consulta");
        Assert.Contains(events, e => e.EventType == "Diagnóstico");
        Assert.Contains(events, e => e.EventType == "Receta");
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
