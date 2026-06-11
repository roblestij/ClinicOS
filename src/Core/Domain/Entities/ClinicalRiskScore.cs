using OS.Domain.Common;

namespace OS.Domain.Entities;

public class ClinicalRiskScore : AggregateRoot
{
    public Guid PatientId { get; set; }
    public string RiskType { get; set; } = string.Empty; // Cardiovascular, Metabolic, Abandonment, Surgical
    public string RiskLevel { get; set; } = string.Empty; // LOW, MEDIUM, HIGH
    public decimal Score { get; set; }
    public string Factors { get; set; } = string.Empty; // JSON serialized factors
    public DateTime CalculatedAt { get; set; } = DateTime.UtcNow;
}
