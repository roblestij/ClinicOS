using OS.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OS.Application.Interfaces
{
    public interface IClinicalRuleService
    {
        Task<IEnumerable<ClinicalRule>> GetActiveRulesAsync();
        Task<IEnumerable<ClinicalAlert>> EvaluateRulesAsync(Guid patientId, Guid performedBy);
        Task<ClinicalRule> CreateRuleAsync(ClinicalRule rule);
    }
}
