using OS.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OS.Application.Interfaces
{
    public interface IClinicalDashboardService
    {
        Task<ClinicalDashboardSummary> GetDashboardSummaryAsync();
        Task<IEnumerable<ClinicalAlert>> GetRecentAlertsAsync(int maxResults = 20);
        Task<IEnumerable<ClinicalRule>> GetRuleHealthSummaryAsync();
        Task<int> GetPatientsWithoutControlCountAsync();
    }

    public class ClinicalDashboardSummary
    {
        public int ActiveAlerts { get; set; }
        public int PendingFollowUps { get; set; }
        public int HighRiskPatients { get; set; }
        public int PatientsWithoutControl { get; set; }
        public int RulesConfigured { get; set; }
    }
}
