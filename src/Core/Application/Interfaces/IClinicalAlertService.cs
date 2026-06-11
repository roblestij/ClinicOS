using OS.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OS.Application.Interfaces
{
    public interface IClinicalAlertService
    {
        Task<ClinicalAlert> CreateAlertAsync(ClinicalAlert alert, Guid createdBy);
        Task<IEnumerable<ClinicalAlert>> GetAlertsByPatientAsync(Guid patientId);
        Task<IEnumerable<ClinicalAlert>> GetActiveAlertsAsync();
        Task<ClinicalAlert?> GetAlertByIdAsync(Guid alertId);
        Task MarkAlertViewedAsync(Guid alertId, Guid viewedBy);
        Task ResolveAlertAsync(Guid alertId, Guid resolvedBy);
        Task IgnoreAlertAsync(Guid alertId, Guid ignoredBy, string reason);
    }
}
