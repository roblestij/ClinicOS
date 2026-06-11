using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Services;

public class ExecutiveDashboardService : IExecutiveDashboardService
{
    private readonly ClinicDbContext _dbContext;
    private readonly IRepository<ClinicalEncounter> _encounterRepository;
    private readonly IRepository<SurgerySchedule> _surgeryScheduleRepository;
    private readonly IRepository<Specialty> _specialtyRepository;
    private readonly IRepository<SpecialtyProfile> _specialtyProfileRepository;
    private readonly IRepository<User> _userRepository;

    public ExecutiveDashboardService(
        ClinicDbContext dbContext,
        IRepository<ClinicalEncounter> encounterRepository,
        IRepository<SurgerySchedule> surgeryScheduleRepository,
        IRepository<Specialty> specialtyRepository,
        IRepository<SpecialtyProfile> specialtyProfileRepository,
        IRepository<User> userRepository)
    {
        _dbContext = dbContext;
        _encounterRepository = encounterRepository;
        _surgeryScheduleRepository = surgeryScheduleRepository;
        _specialtyRepository = specialtyRepository;
        _specialtyProfileRepository = specialtyProfileRepository;
        _userRepository = userRepository;
    }

    public async Task<ExecutiveMetrics> GetExecutiveMetricsAsync(DateTime startDate, DateTime endDate)
    {
        var metrics = new ExecutiveMetrics();

        metrics.Operational = await GetOperationalMetricsAsync(startDate, endDate);
        metrics.Financial = await GetFinancialMetricsAsync(startDate, endDate);
        metrics.Productivity = await GetProductivityMetricsAsync(startDate, endDate);
        metrics.OperatingRoom = await GetOperatingRoomMetricsAsync(startDate, endDate);
        metrics.Enterprise = await GetEnterpriseMetricsAsync();

        return metrics;
    }

    private async Task<EnterpriseMetrics> GetEnterpriseMetricsAsync()
    {
        var activePatients = await _dbContext.Patients.CountAsync();
        var clinicalAlerts = await _dbContext.ClinicalAlerts.CountAsync(a => !a.ViewedAt.HasValue);
        var pendingTasks = await _dbContext.PatientTasks.CountAsync(t => !t.Completed);
        var pendingReminders = await _dbContext.PatientReminders.CountAsync(r => !r.Sent);
        var activeUsers = await _dbContext.Users.CountAsync(u => u.IsActive);
        var authorizedDevices = await _dbContext.HardwareBindings.CountAsync();

        return new EnterpriseMetrics
        {
            ActivePatients = activePatients,
            ClinicalAlerts = clinicalAlerts,
            PendingFollowUps = pendingTasks + pendingReminders,
            ActiveUsers = activeUsers,
            AuthorizedDevices = authorizedDevices
        };
    }

    private async Task<OperationalMetrics> GetOperationalMetricsAsync(DateTime startDate, DateTime endDate)
    {
        var encounters = await _encounterRepository.FindAsync(e => e.CreatedAt >= startDate && e.CreatedAt <= endDate);
        var encounterList = encounters.ToList();

        var days = (endDate - startDate).Days + 1;
        var consultationsPerDay = days > 0 ? (int)(encounterList.Count / (double)days) : 0;

        var consultationsBySpecialty = new Dictionary<string, int>();
        var consultationsByDoctor = new Dictionary<string, int>();

        // Get all specialty profiles and users for lookup
        var specialtyProfiles = await _specialtyProfileRepository.GetAllAsync();
        var users = await _userRepository.GetAllAsync();

        foreach (var encounter in encounterList)
        {
            // Get specialty from SpecialtyProfile
            var specialtyProfile = specialtyProfiles.FirstOrDefault(sp => sp.Id == encounter.SpecialtyProfileId);
            var specialty = specialtyProfile?.Name ?? "Unassigned";

            // Get doctor name from User
            var doctor = users.FirstOrDefault(u => u.Id == encounter.ProviderId);
            var doctorName = doctor?.Username ?? "Unknown Provider";

            if (consultationsBySpecialty.ContainsKey(specialty))
                consultationsBySpecialty[specialty]++;
            else
                consultationsBySpecialty[specialty] = 1;

            if (consultationsByDoctor.ContainsKey(doctorName))
                consultationsByDoctor[doctorName]++;
            else
                consultationsByDoctor[doctorName] = 1;
        }

        return new OperationalMetrics
        {
            ConsultationsPerDay = consultationsPerDay,
            ConsultationsBySpecialty = consultationsBySpecialty,
            ConsultationsByDoctor = consultationsByDoctor
        };
    }

    private Task<FinancialMetrics> GetFinancialMetricsAsync(DateTime startDate, DateTime endDate)
    {
        // Financial module not available - return empty metrics with message
        return Task.FromResult(new FinancialMetrics
        {
            EstimatedBilling = 0,
            RevenueBySpecialty = new Dictionary<string, decimal>(),
            RevenueByDoctor = new Dictionary<string, decimal>(),
            Message = "Financial information not available - billing module not implemented"
        });
    }

    private async Task<ProductivityMetrics> GetProductivityMetricsAsync(DateTime startDate, DateTime endDate)
    {
        var encounters = await _encounterRepository.FindAsync(e => e.CreatedAt >= startDate && e.CreatedAt <= endDate);
        var encounterList = encounters.ToList();

        // Average consultation time (simplified - would need actual duration data)
        decimal averageConsultationTime = 15; // Default 15 minutes

        // Average wait time (simplified - would need actual wait time data)
        decimal averageWaitTime = 10; // Default 10 minutes

        // Cancellation rate
        var totalEncounters = encounterList.Count;
        var cancelledEncounters = encounterList.Count(e => e.Status == "Cancelled" || e.Status == "NoShow");
        decimal cancellationRate = totalEncounters > 0 ? (decimal)cancelledEncounters / totalEncounters * 100 : 0;

        return new ProductivityMetrics
        {
            AverageConsultationTime = averageConsultationTime,
            AverageWaitTime = averageWaitTime,
            CancellationRate = cancellationRate
        };
    }

    private async Task<OperatingRoomMetrics> GetOperatingRoomMetricsAsync(DateTime startDate, DateTime endDate)
    {
        var surgeries = await _surgeryScheduleRepository.FindAsync(s => s.ScheduledDateTime >= startDate && s.ScheduledDateTime <= endDate);
        var surgeryList = surgeries.ToList();

        var totalSurgeries = surgeryList.Count;
        var cancelledSurgeries = surgeryList.Count(s => s.Status == "Cancelled");
        var completedSurgeries = surgeryList.Count(s => s.Status == "Completed");

        decimal utilizationRate = totalSurgeries > 0 ? (decimal)completedSurgeries / totalSurgeries * 100 : 0;

        return new OperatingRoomMetrics
        {
            UtilizationRate = utilizationRate,
            Cancellations = cancelledSurgeries,
            ProceduresPerformed = completedSurgeries
        };
    }
}
