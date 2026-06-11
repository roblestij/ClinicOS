using OS.Application.Interfaces;
using OS.Infrastructure.Data;
using ApplicationAuditService = OS.Application.Interfaces.IAuditService;

namespace OS.Infrastructure.Services;

/// <summary>
/// Event bus para módulos clínicos: garantiza trazabilidad inmutable.
/// Cada evento se persiste en AuditDbContext antes de ser procesado.
/// </summary>
public interface IClinicalEventBus
{
    /// <summary>
    /// Publica evento clínico (se persiste inmediatamente en auditoría).
    /// </summary>
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) where TEvent : ClinicalEvent;

    /// <summary>
    /// Se suscribe a eventos de un tipo específico.
    /// </summary>
    void Subscribe<TEvent>(Func<TEvent, Task> handler) where TEvent : ClinicalEvent;
}

/// <summary>
/// Clase base para todos los eventos clínicos.
/// </summary>
public abstract class ClinicalEvent
{
    public Guid EventId { get; set; } = Guid.NewGuid();
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public Guid TriggeredByUserId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string? RelatedEntityId { get; set; }
    public string? Description { get; set; }
}

/// <summary>
/// Eventos clínicos específicos.
/// </summary>

public sealed class PatientDiagnosedEvent : ClinicalEvent
{
    public Guid PatientId { get; set; }
    public Guid DiagnosisId { get; set; }
    public string DiagnosisCode { get; set; } = string.Empty; // ICD-10
    public string DiagnosisName { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty; // MILD, MODERATE, SEVERE
    public Guid SpecialtyId { get; set; }
}

public sealed class MedicationPrescribedEvent : ClinicalEvent
{
    public Guid PatientId { get; set; }
    public Guid MedicationOrderId { get; set; }
    public string MedicationName { get; set; } = string.Empty;
    public string Dosage { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string Frequency { get; set; } = string.Empty;
    public int DurationDays { get; set; }
}

public sealed class ImagingOrderCreatedEvent : ClinicalEvent
{
    public Guid PatientId { get; set; }
    public Guid ImagingOrderId { get; set; }
    public string ImagingType { get; set; } = string.Empty; // X-RAY, CT, MRI, ULTRASOUND
    public string BodyPart { get; set; } = string.Empty;
    public string Indication { get; set; } = string.Empty;
}

public sealed class LabOrderCreatedEvent : ClinicalEvent
{
    public Guid PatientId { get; set; }
    public Guid LabOrderId { get; set; }
    public string TestName { get; set; } = string.Empty;
    public List<string> Parameters { get; set; } = new();
}

public sealed class ClinicalEncounterCreatedEvent : ClinicalEvent
{
    public Guid PatientId { get; set; }
    public Guid EncounterId { get; set; }
    public string EncounterType { get; set; } = string.Empty; // CONSULTATION, SURGERY, HOSPITALIZATION
    public Guid SpecialtyId { get; set; }
    public string ChiefComplaint { get; set; } = string.Empty;
}

public sealed class RecipeSignedEvent : ClinicalEvent
{
    public Guid PatientId { get; set; }
    public Guid RecipeId { get; set; }
    public string RecipeContent { get; set; } = string.Empty;
    public string DigitalSignature { get; set; } = string.Empty; // Base64-encoded RSA signature
    public Guid PhysicianId { get; set; }
}

/// <summary>
/// Implementación del event bus clínico.
/// </summary>
public sealed class ClinicalEventBus : IClinicalEventBus
{
    private readonly ApplicationAuditService _auditService;
    private readonly AuditDbContext _auditDbContext;
    private readonly Dictionary<Type, List<Delegate>> _subscribers = new();

    public ClinicalEventBus(
        ApplicationAuditService auditService,
        AuditDbContext auditDbContext)
    {
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
        _auditDbContext = auditDbContext ?? throw new ArgumentNullException(nameof(auditDbContext));
    }

    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) where TEvent : ClinicalEvent
    {
        if (@event == null)
            throw new ArgumentNullException(nameof(@event));

        @event.EventType = typeof(TEvent).Name;

        try
        {
            // Paso 1: Persistir evento en auditoría (append-only)
            await PersistEventAsync(@event, cancellationToken).ConfigureAwait(false);

            // Paso 2: Ejecutar handlers suscritos (en memoria)
            await ExecuteSubscribersAsync(@event, cancellationToken).ConfigureAwait(false);

            // Paso 3: Registrar en auditoría que el evento fue procesado
            await _auditService.LogInfoAsync(
                "CLINICAL_EVENT",
                @event.EventType,
                $"Evento clínico procesado: {@event.Description}",
                @event.TriggeredByUserId).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _auditService.LogCriticalAsync(
                "CLINICAL_EVENT",
                "EVENT_PROCESSING_FAILED",
                $"Fallo en procesamiento de evento {@event.EventType}: {ex.Message}").ConfigureAwait(false);

            throw;
        }
    }

    public void Subscribe<TEvent>(Func<TEvent, Task> handler) where TEvent : ClinicalEvent
    {
        var eventType = typeof(TEvent);

        if (!_subscribers.ContainsKey(eventType))
            _subscribers[eventType] = new List<Delegate>();

        _subscribers[eventType].Add(handler);
    }

    private async Task PersistEventAsync<TEvent>(TEvent @event, CancellationToken cancellationToken) where TEvent : ClinicalEvent
    {
        try
        {
            // Serializar evento a JSON y persistir como audit log
            var eventJson = System.Text.Json.JsonSerializer.Serialize(@event);
            var eventHash = System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(eventJson));

            await _auditService.LogAsync(
                @event.EventType,
                "ClinicalEvent",
                @event.RelatedEntityId,
                null,
                eventJson,
                cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"No se pudo persistir evento {@event.EventType}", ex);
        }
    }

    private async Task ExecuteSubscribersAsync<TEvent>(TEvent @event, CancellationToken cancellationToken) where TEvent : ClinicalEvent
    {
        var eventType = typeof(TEvent);

        if (!_subscribers.TryGetValue(eventType, out var handlers))
            return;

        var tasks = handlers
            .Cast<Func<TEvent, Task>>()
            .Select(handler => handler(@event))
            .ToList();

        try
        {
            await Task.WhenAll(tasks).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await _auditService.LogErrorAsync(
                "CLINICAL_EVENT",
                "SUBSCRIBER_EXECUTION_FAILED",
                $"Error en ejecución de handlers para evento {@event.EventType}: {ex.Message}").ConfigureAwait(false);

            throw;
        }
    }
}
