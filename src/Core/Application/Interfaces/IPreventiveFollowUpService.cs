using OS.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OS.Application.Interfaces
{
    public interface IPreventiveFollowUpService
    {
        Task<IEnumerable<ClinicalAlert>> GeneratePreventiveFollowUpAlertsAsync(Guid patientId, Guid performedBy);
        Task<IEnumerable<ClinicalAlert>> GetPendingFollowUpsAsync();
    }
}
