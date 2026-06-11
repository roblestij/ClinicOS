using Microsoft.EntityFrameworkCore;
using OS.Domain.Entities;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Services;

public class ClinicalTimelineEvent
{
    public DateTime Timestamp { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public Guid? UserId { get; set; }
    public string? Details { get; set; }
}

public class ClinicalTraceabilityService
{
    private readonly ClinicDbContext _dbContext;

    public ClinicalTraceabilityService(ClinicDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<List<ClinicalTimelineEvent>> GetPatientTimelineAsync(Guid patientId, DateTime? from = null, DateTime? to = null)
    {
        var events = new List<ClinicalTimelineEvent>();

        // Get audit logs related to patient
        var auditLogs = await _dbContext.AuditLogs
            .Where(a => a.EntityId == patientId.ToString() || (a.EntityId ?? string.Empty).StartsWith($"Patient:{patientId}"))
            .Where(a => !from.HasValue || a.CreatedAt >= from.Value)
            .Where(a => !to.HasValue || a.CreatedAt <= to.Value)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync();

        foreach (var log in auditLogs)
        {
            events.Add(new ClinicalTimelineEvent
            {
                Timestamp = log.CreatedAt,
                EventType = "AUDIT",
                EntityType = log.EntityType,
                EntityId = log.EntityId ?? string.Empty,
                Action = log.Action,
                UserId = log.CreatedBy,
                Details = log.GetSummary()
            });
        }

        // Get clinical encounters
        var encounters = await _dbContext.ClinicalEncounters
            .Where(e => e.PatientId == patientId)
            .Where(e => !from.HasValue || e.CreatedAt >= from.Value)
            .Where(e => !to.HasValue || e.CreatedAt <= to.Value)
            .OrderBy(e => e.CreatedAt)
            .ToListAsync();

        foreach (var encounter in encounters)
        {
            events.Add(new ClinicalTimelineEvent
            {
                Timestamp = encounter.CreatedAt,
                EventType = "ENCOUNTER",
                EntityType = "ClinicalEncounter",
                EntityId = encounter.Id.ToString(),
                Action = "CREATED",
                UserId = encounter.CreatedBy,
                Details = $"Encounter created: {encounter.Id}"
            });

            if (!string.IsNullOrEmpty(encounter.DigitalSignature))
            {
                events.Add(new ClinicalTimelineEvent
                {
                    Timestamp = encounter.UpdatedAt ?? DateTime.UtcNow,
                    EventType = "SIGNATURE",
                    EntityType = "ClinicalEncounter",
                    EntityId = encounter.Id.ToString(),
                    Action = "SIGNED",
                    UserId = encounter.UpdatedBy,
                    Details = encounter.DigitalSignature
                });
            }
        }

        // Get consent records
        var consents = await _dbContext.ConsentRecords
            .Where(c => c.SubjectId == patientId && c.SubjectType == "Patient")
            .Where(c => !from.HasValue || c.AcceptedAtUtc >= from.Value)
            .Where(c => !to.HasValue || c.AcceptedAtUtc <= to.Value)
            .OrderBy(c => c.AcceptedAtUtc)
            .ToListAsync();

        foreach (var consent in consents)
        {
            events.Add(new ClinicalTimelineEvent
            {
                Timestamp = consent.AcceptedAtUtc,
                EventType = "CONSENT",
                EntityType = "ConsentRecord",
                EntityId = consent.Id.ToString(),
                Action = consent.ConsentType.ToString(),
                UserId = consent.AcceptedByUserId,
                Details = $"Consent accepted: {consent.ConsentType} v{consent.Version}"
            });

            if (consent.RevokedAtUtc.HasValue)
            {
                events.Add(new ClinicalTimelineEvent
                {
                    Timestamp = consent.RevokedAtUtc.Value,
                    EventType = "CONSENT",
                    EntityType = "ConsentRecord",
                    EntityId = consent.Id.ToString(),
                    Action = "REVOKED",
                    UserId = consent.UpdatedBy,
                    Details = $"Consent revoked: {consent.RevocationReason}"
                });
            }
        }

        // Get clinical alerts
        var alerts = await _dbContext.ClinicalAlerts
            .Where(a => a.PatientId == patientId)
            .Where(a => !from.HasValue || a.CreatedAt >= from.Value)
            .Where(a => !to.HasValue || a.CreatedAt <= to.Value)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync();

        foreach (var alert in alerts)
        {
            events.Add(new ClinicalTimelineEvent
            {
                Timestamp = alert.CreatedAt,
                EventType = "ALERT",
                EntityType = "ClinicalAlert",
                EntityId = alert.Id.ToString(),
                Action = alert.AlertType,
                UserId = alert.ViewedBy,
                Details = $"Alert: {alert.AlertType}"
            });
        }

        return events.OrderBy(e => e.Timestamp).ToList();
    }

    public async Task<List<ClinicalTimelineEvent>> GetEncounterTimelineAsync(Guid encounterId)
    {
        var events = new List<ClinicalTimelineEvent>();

        var encounter = await _dbContext.ClinicalEncounters.FindAsync(encounterId);
        if (encounter == null)
            return events;

        // Get audit logs for encounter
        var auditLogs = await _dbContext.AuditLogs
            .Where(a => a.EntityId == encounterId.ToString() || (a.EntityId ?? string.Empty).StartsWith($"Encounter:{encounterId}"))
            .OrderBy(a => a.CreatedAt)
            .ToListAsync();

        foreach (var log in auditLogs)
        {
            events.Add(new ClinicalTimelineEvent
            {
                Timestamp = log.CreatedAt,
                EventType = "AUDIT",
                EntityType = log.EntityType,
                EntityId = log.EntityId ?? string.Empty,
                Action = log.Action,
                UserId = log.CreatedBy,
                Details = log.GetSummary()
            });
        }

        // Get immutable audit logs
        var immutableLogs = await _dbContext.ImmutableAuditLogs
            .Where(i => i.EntityId.HasValue && (i.EntityId.Value.ToString() == encounterId.ToString() || i.EntityId.Value.ToString().StartsWith($"Encounter:{encounterId}")))
            .OrderBy(i => i.Timestamp)
            .ToListAsync();

        foreach (var log in immutableLogs)
        {
            events.Add(new ClinicalTimelineEvent
            {
                Timestamp = log.Timestamp,
                EventType = "IMMUTABLE_AUDIT",
                EntityType = log.EntityType ?? "Unknown",
                EntityId = log.EntityId?.ToString() ?? string.Empty,
                Action = log.ActionType,
                UserId = log.UserId,
                Details = $"Hash: {log.ContentHash}"
            });
        }

        // Get access logs
        var accessLogs = await _dbContext.AccessLogs
            .Where(a => a.Resource.Contains(encounterId.ToString()))
            .OrderBy(a => a.AttemptAt)
            .ToListAsync();

        foreach (var log in accessLogs)
        {
            events.Add(new ClinicalTimelineEvent
            {
                Timestamp = log.AttemptAt,
                EventType = "ACCESS",
                EntityType = "AccessLog",
                EntityId = log.Id.ToString(),
                Action = log.Action,
                UserId = log.UserId,
                Details = $"Granted: {log.Granted}, IP: {log.IpAddress}"
            });
        }

        return events.OrderBy(e => e.Timestamp).ToList();
    }

    public async Task<List<ClinicalTimelineEvent>> GetUserTimelineAsync(Guid userId, DateTime? from = null, DateTime? to = null)
    {
        var events = new List<ClinicalTimelineEvent>();

        // Get audit logs by user
        var auditLogs = await _dbContext.AuditLogs
            .Where(a => a.CreatedBy == userId)
            .Where(a => !from.HasValue || a.CreatedAt >= from.Value)
            .Where(a => !to.HasValue || a.CreatedAt <= to.Value)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync();

        foreach (var log in auditLogs)
        {
            events.Add(new ClinicalTimelineEvent
            {
                Timestamp = log.CreatedAt,
                EventType = "AUDIT",
                EntityType = log.EntityType,
                EntityId = log.EntityId ?? string.Empty,
                Action = log.Action,
                UserId = log.CreatedBy,
                Details = log.GetSummary()
            });
        }

        // Get access logs by user
        var accessLogs = await _dbContext.AccessLogs
            .Where(a => a.UserId == userId)
            .Where(a => !from.HasValue || a.AttemptAt >= from.Value)
            .Where(a => !to.HasValue || a.AttemptAt <= to.Value)
            .OrderBy(a => a.AttemptAt)
            .ToListAsync();

        foreach (var log in accessLogs)
        {
            events.Add(new ClinicalTimelineEvent
            {
                Timestamp = log.AttemptAt,
                EventType = "ACCESS",
                EntityType = "AccessLog",
                EntityId = log.Id.ToString(),
                Action = log.Action,
                UserId = log.UserId,
                Details = $"Granted: {log.Granted}, Resource: {log.Resource}"
            });
        }

        return events.OrderBy(e => e.Timestamp).ToList();
    }
}
