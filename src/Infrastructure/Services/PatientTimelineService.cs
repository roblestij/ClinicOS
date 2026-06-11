using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Services;

public sealed class PatientTimelineService : IPatientTimelineService
{
    private readonly ClinicDbContext _db;
    private readonly IImmutableAuditService? _immutableAudit;

    public PatientTimelineService(ClinicDbContext db, IImmutableAuditService? immutableAudit = null)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _immutableAudit = immutableAudit;
    }

    public async Task<IReadOnlyList<TimelineEvent>> GetUnifiedTimelineAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var events = new List<TimelineEvent>();

        var encounters = await _db.ClinicalEncounters.Where(e => e.PatientId == patientId).ToListAsync(cancellationToken);
        events.AddRange(encounters.Select(e => new TimelineEvent
        {
            OccurredAt = e.CreatedAt,
            EventType = "Consulta",
            Description = e.ChiefComplaint ?? "Encounter"
        }));

        events.AddRange(encounters.SelectMany(e => e.Diagnoses).Distinct().Select(d => new TimelineEvent
        {
            OccurredAt = encounters.Where(x => x.Diagnoses.Contains(d)).Max(x => x.CreatedAt),
            EventType = "Diagnóstico",
            Description = d
        }));

        events.AddRange(encounters.SelectMany(e => e.Prescriptions).Distinct().Select(p => new TimelineEvent
        {
            OccurredAt = encounters.Where(x => x.Prescriptions.Contains(p)).Max(x => x.CreatedAt),
            EventType = "Receta",
            Description = p
        }));

        var schedules = await _db.SurgerySchedules.Where(s => s.PatientId == patientId).ToListAsync(cancellationToken);
        events.AddRange(schedules.Select(s => new TimelineEvent
        {
            OccurredAt = s.ScheduledDateTime,
            EventType = "Cirugía",
            Description = $"{s.OperatingRoomNumber} — {s.Status}"
        }));

        var labOrders = await _db.LabOrders.Where(o => o.PatientId == patientId).ToListAsync(cancellationToken);
        events.AddRange(labOrders.Select(o => new TimelineEvent
        {
            OccurredAt = o.RequestDate,
            EventType = "Laboratorio",
            Description = o.ClinicalDiagnosis ?? o.Status
        }));

        var labResults = await _db.LabResults
            .Where(r => labOrders.Select(o => o.Id).Contains(r.LabOrderId))
            .ToListAsync(cancellationToken);
        events.AddRange(labResults.Select(r => new TimelineEvent
        {
            OccurredAt = r.AnalysisDate,
            EventType = "ResultadoLab",
            Description = $"{r.ParameterName}: {r.Value} {r.Unit}"
        }));

        var imagingOrders = await _db.ImagingOrders.Where(o => o.PatientId == patientId).ToListAsync(cancellationToken);
        events.AddRange(imagingOrders.Select(o => new TimelineEvent
        {
            OccurredAt = o.RequestDate,
            EventType = "Estudio",
            Description = o.ClinicalIndication ?? o.Status
        }));

        var imagingResults = await _db.ImagingResults
            .Where(r => imagingOrders.Select(o => o.Id).Contains(r.ImagingOrderId))
            .ToListAsync(cancellationToken);
        events.AddRange(imagingResults.Select(r => new TimelineEvent
        {
            OccurredAt = r.InterpretationDate,
            EventType = "ReporteImagen",
            Description = r.Conclusions.Length > 120 ? r.Conclusions[..120] : r.Conclusions
        }));

        if (_immutableAudit is not null)
        {
            var auditEntries = await _db.ImmutableAuditLogs
                .Where(a => a.EntityId == patientId)
                .OrderByDescending(a => a.Timestamp)
                .Take(50)
                .ToListAsync(cancellationToken);

            events.AddRange(auditEntries.Select(a => new TimelineEvent
            {
                OccurredAt = a.Timestamp,
                EventType = "Auditoría",
                Description = $"{a.ActionType}: {a.EntityType}"
            }));
        }

        return events.OrderByDescending(e => e.OccurredAt).ToList();
    }
}
