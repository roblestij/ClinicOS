using OS.Application.Interfaces;
using OS.Domain.Entities;

namespace OS.Infrastructure.Services;

public class OutcomeTrackingService : IOutcomeTrackingService
{
    private readonly IRepository<OutcomeMeasure> _outcomeMeasureRepository;
    private readonly IRepository<OutcomeSeries> _outcomeSeriesRepository;
    private readonly IRepository<ClinicalEncounter> _encounterRepository;
    private readonly IRepository<SpecialtyProfile> _specialtyProfileRepository;
    private readonly IUnitOfWork _unitOfWork;

    public OutcomeTrackingService(
        IRepository<OutcomeMeasure> outcomeMeasureRepository,
        IRepository<OutcomeSeries> outcomeSeriesRepository,
        IRepository<ClinicalEncounter> encounterRepository,
        IRepository<SpecialtyProfile> specialtyProfileRepository,
        IUnitOfWork unitOfWork)
    {
        _outcomeMeasureRepository = outcomeMeasureRepository;
        _outcomeSeriesRepository = outcomeSeriesRepository;
        _encounterRepository = encounterRepository;
        _specialtyProfileRepository = specialtyProfileRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<OutcomeMeasure> CreateOutcomeMeasureAsync(OutcomeMeasure measure)
    {
        await _outcomeMeasureRepository.AddAsync(measure);
        await _unitOfWork.SaveChangesAsync();
        return measure;
    }

    public async Task<OutcomeSeries> RecordOutcomeAsync(Guid patientId, Guid outcomeMeasureId, decimal value, string? notes = null, Guid? recordedBy = null)
    {
        var series = new OutcomeSeries
        {
            PatientId = patientId,
            OutcomeMeasureId = outcomeMeasureId,
            Value = value,
            RecordedAt = DateTime.UtcNow,
            Notes = notes,
            RecordedBy = recordedBy
        };

        await _outcomeSeriesRepository.AddAsync(series);
        await _unitOfWork.SaveChangesAsync();
        return series;
    }

    public async Task<PatientOutcome> GetPatientOutcomeAsync(Guid patientId, Guid outcomeMeasureId)
    {
        var measure = await _outcomeMeasureRepository.GetByIdAsync(outcomeMeasureId);
        if (measure == null)
            throw new InvalidOperationException("Outcome measure not found");

        var series = await _outcomeSeriesRepository.FindAsync(s => s.PatientId == patientId && s.OutcomeMeasureId == outcomeMeasureId);
        var history = series.OrderByDescending(s => s.RecordedAt).ToList();

        // Get clinical context from encounters
        var encounters = await _encounterRepository.FindAsync(e => e.PatientId == patientId);
        var recentEncounters = encounters.OrderByDescending(e => e.CreatedAt).Take(5).ToList();

        // Get specialty context
        var specialtyProfiles = await _specialtyProfileRepository.GetAllAsync();
        var relevantSpecialty = specialtyProfiles.FirstOrDefault(sp => sp.TemplateBindings.Contains(measure.Category));

        if (!history.Any())
        {
            return new PatientOutcome
            {
                PatientId = patientId,
                OutcomeMeasureId = outcomeMeasureId,
                MeasureName = measure.Name,
                CurrentValue = 0,
                TargetValue = measure.TargetValue,
                Trend = "Stable",
                LastRecorded = DateTime.UtcNow,
                History = history,
                ClinicalStatus = "No data recorded",
                LastEncounterDate = recentEncounters.FirstOrDefault()?.CreatedAt,
                SpecialtyContext = relevantSpecialty?.Name
            };
        }

        var latest = history.First();
        var trend = await CalculateTrendAsync(patientId, outcomeMeasureId);

        // Calculate variation from previous
        decimal? variation = null;
        if (history.Count > 1)
        {
            variation = latest.Value - history[1].Value;
        }

        // Determine clinical status based on value vs target
        string clinicalStatus;
        if (latest.Value <= measure.TargetValue)
            clinicalStatus = "On Target";
        else if (latest.Value <= measure.TargetValue * 1.1m)
            clinicalStatus = "Slightly Elevated";
        else
            clinicalStatus = "Requires Attention";

        return new PatientOutcome
        {
            PatientId = patientId,
            OutcomeMeasureId = outcomeMeasureId,
            MeasureName = measure.Name,
            CurrentValue = latest.Value,
            TargetValue = measure.TargetValue,
            Trend = trend,
            LastRecorded = latest.RecordedAt,
            Variation = variation,
            History = history,
            ClinicalStatus = clinicalStatus,
            LastEncounterDate = recentEncounters.FirstOrDefault()?.CreatedAt,
            SpecialtyContext = relevantSpecialty?.Name
        };
    }

    public async Task<List<PatientOutcome>> GetPatientOutcomesAsync(Guid patientId)
    {
        var measures = await _outcomeMeasureRepository.GetAllAsync();
        var outcomes = new List<PatientOutcome>();

        foreach (var measure in measures)
        {
            try
            {
                var outcome = await GetPatientOutcomeAsync(patientId, measure.Id);
                outcomes.Add(outcome);
            }
            catch
            {
                // Skip if no data
            }
        }

        return outcomes;
    }

    public async Task<string> CalculateTrendAsync(Guid patientId, Guid outcomeMeasureId)
    {
        var series = await _outcomeSeriesRepository.FindAsync(s => s.PatientId == patientId && s.OutcomeMeasureId == outcomeMeasureId);
        var history = series.OrderByDescending(s => s.RecordedAt).Take(5).ToList();

        if (history.Count < 2)
            return "Stable";

        var latest = history.First();
        var previous = history[1];

        // Simple trend calculation based on direction
        if (latest.Value < previous.Value)
            return "Improving";
        else if (latest.Value > previous.Value)
            return "Worsening";
        else
            return "Stable";
    }

    public async Task<List<OutcomeMeasure>> GetOutcomeMeasuresByCategoryAsync(string category)
    {
        var measures = await _outcomeMeasureRepository.GetAllAsync();
        return measures.Where(m => m.Category == category).ToList();
    }
}
