namespace OS.Domain.Entities;

public class PatientOutcome
{
    public Guid PatientId { get; set; }
    public Guid OutcomeMeasureId { get; set; }
    public string MeasureName { get; set; } = string.Empty;
    public decimal CurrentValue { get; set; }
    public decimal? TargetValue { get; set; }
    public string Trend { get; set; } = "Stable"; // Improving, Stable, Worsening
    public DateTime LastRecorded { get; set; }
    public decimal? Variation { get; set; }
    public List<OutcomeSeries> History { get; set; } = new();
    public string ClinicalStatus { get; set; } = string.Empty; // On Target, Slightly Elevated, Requires Attention
    public DateTime? LastEncounterDate { get; set; }
    public string? SpecialtyContext { get; set; }
}
