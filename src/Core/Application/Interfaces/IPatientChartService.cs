using OS.Domain.Entities;
using System;
using System.Threading.Tasks;

namespace OS.Application.Interfaces
{
    public interface IPatientChartService
    {
        Task<PatientChart> GetPatientChartAsync(Guid patientId);
        Task<PatientChart> BuildPatientChartAsync(Guid patientId);
    }
}
