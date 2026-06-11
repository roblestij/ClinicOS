using OS.Domain.Common;

namespace OS.Domain.Entities;

public class OutcomeMeasure : AggregateRoot
{
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty; // Diabetes, Hypertension, Obesity, Cardiology
    public string Unit { get; set; } = string.Empty;
    public decimal? MinValue { get; set; }
    public decimal? MaxValue { get; set; }
    public decimal? TargetValue { get; set; }
    public string Description { get; set; } = string.Empty;
}
