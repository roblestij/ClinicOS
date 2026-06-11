using OS.Domain.Entities;

namespace OS.Application.Interfaces;

public interface IOutcomeTrackingService
{
    Task<OutcomeMeasure> CreateOutcomeMeasureAsync(OutcomeMeasure measure);
    Task<OutcomeSeries> RecordOutcomeAsync(Guid patientId, Guid outcomeMeasureId, decimal value, string? notes = null, Guid? recordedBy = null);
    Task<PatientOutcome> GetPatientOutcomeAsync(Guid patientId, Guid outcomeMeasureId);
    Task<List<PatientOutcome>> GetPatientOutcomesAsync(Guid patientId);
    Task<string> CalculateTrendAsync(Guid patientId, Guid outcomeMeasureId);
    Task<List<OutcomeMeasure>> GetOutcomeMeasuresByCategoryAsync(string category);
}
