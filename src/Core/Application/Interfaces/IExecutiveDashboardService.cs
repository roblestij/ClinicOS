namespace OS.Application.Interfaces;

public interface IExecutiveDashboardService
{
    Task<ExecutiveMetrics> GetExecutiveMetricsAsync(DateTime startDate, DateTime endDate);
}

public class ExecutiveMetrics
{
    public OperationalMetrics Operational { get; set; } = new();
    public FinancialMetrics Financial { get; set; } = new();
    public ProductivityMetrics Productivity { get; set; } = new();
    public OperatingRoomMetrics OperatingRoom { get; set; } = new();
    public EnterpriseMetrics Enterprise { get; set; } = new();
}

public class OperationalMetrics
{
    public int ConsultationsPerDay { get; set; }
    public Dictionary<string, int> ConsultationsBySpecialty { get; set; } = new();
    public Dictionary<string, int> ConsultationsByDoctor { get; set; } = new();
}

public class FinancialMetrics
{
    public decimal EstimatedBilling { get; set; }
    public Dictionary<string, decimal> RevenueBySpecialty { get; set; } = new();
    public Dictionary<string, decimal> RevenueByDoctor { get; set; } = new();
    public string? Message { get; set; }
}

public class ProductivityMetrics
{
    public decimal AverageConsultationTime { get; set; }
    public decimal AverageWaitTime { get; set; }
    public decimal CancellationRate { get; set; }
}

public class OperatingRoomMetrics
{
    public decimal UtilizationRate { get; set; }
    public int Cancellations { get; set; }
    public int ProceduresPerformed { get; set; }
}

public class EnterpriseMetrics
{
    public int ActivePatients { get; set; }
    public int ClinicalAlerts { get; set; }
    public int PendingFollowUps { get; set; }
    public int ActiveUsers { get; set; }
    public int AuthorizedDevices { get; set; }
}
