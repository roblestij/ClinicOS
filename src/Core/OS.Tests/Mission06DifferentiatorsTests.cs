using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;
using OS.Infrastructure.Services;
using Xunit;

namespace OS.Tests;

public class Mission06DifferentiatorsTests
{
    [Fact]
    public async Task SpecialtyMarketplace_Export_Import_Validate_Install_Works()
    {
        await using var context = CreateContext();
        var audit = new TestAudit();
        var marketplaceService = new SpecialtyMarketplaceService(
            new TestRepository<SpecialtyProfile>(context),
            new TestRepository<SpecialtyPackage>(context),
            new TestUnitOfWork(context)
        );

        // Create a specialty profile
        var profile = new SpecialtyProfile
        {
            Code = "CARDIO",
            Name = "Cardiology",
            Theme = "Default",
            EnabledWidgets = "[]",
            TemplateBindings = "{}",
            ValidationRules = "{}",
            ClinicalRuleBindings = "{}"
        };
        context.SpecialtyProfiles.Add(profile);
        await context.SaveChangesAsync();

        // Export package
        var packageJson = await marketplaceService.ExportPackageAsync(profile.Id);
        Assert.NotNull(packageJson);
        Assert.Contains("Cardiology", packageJson);

        // Import package
        var importedPackage = await marketplaceService.ImportPackageAsync(packageJson);
        Assert.NotNull(importedPackage);
        Assert.Equal("Cardiology", importedPackage.Name);
        Assert.Equal("CARDIO", importedPackage.SpecialtyCode);

        // Validate package
        var isValid = await marketplaceService.ValidatePackageAsync(importedPackage);
        Assert.True(isValid);

        // Clean up for install test
        context.SpecialtyProfiles.Remove(profile);
        await context.SaveChangesAsync();

        // Install package
        var installResult = await marketplaceService.InstallPackageAsync(importedPackage);
        Assert.True(installResult);

        var installed = await context.SpecialtyProfiles.FirstOrDefaultAsync(sp => sp.Code == "CARDIO");
        Assert.NotNull(installed);
        Assert.Equal("Cardiology", installed!.Name);
    }

    [Fact]
    public async Task RiskEngine_Calculates_Cardiovascular_Risk()
    {
        await using var context = CreateContext();
        var riskEngine = new ClinicalRiskEngine(
            new TestRepository<Patient>(context),
            new TestRepository<ClinicalRiskScore>(context),
            new TestRepository<ClinicalEncounter>(context),
            new TestRepository<PatientChronicCondition>(context),
            new TestRepository<PatientActiveProblem>(context),
            new TestUnitOfWork(context)
        );

        // Create a patient
        var patient = new Patient
        {
            FirstName = "Test",
            LastName = "Patient",
            DateOfBirth = DateTime.UtcNow.AddYears(-60),
            Gender = OS.Domain.Enums.Gender.Male
        };
        context.Patients.Add(patient);
        await context.SaveChangesAsync();

        // Calculate cardiovascular risk
        var riskLevel = await riskEngine.CalculateCardiovascularRiskAsync(patient.Id);
        Assert.NotNull(riskLevel);
        Assert.Contains(riskLevel, new[] { "LOW", "MEDIUM", "HIGH" });

        // Verify risk score was saved
        var riskScore = await context.ClinicalRiskScores
            .FirstOrDefaultAsync(rs => rs.PatientId == patient.Id && rs.RiskType == "Cardiovascular");
        Assert.NotNull(riskScore);
        Assert.Equal(riskLevel, riskScore!.RiskLevel);
    }

    [Fact]
    public async Task RiskEngine_Calculates_Metabolic_Risk()
    {
        await using var context = CreateContext();
        var riskEngine = new ClinicalRiskEngine(
            new TestRepository<Patient>(context),
            new TestRepository<ClinicalRiskScore>(context),
            new TestRepository<ClinicalEncounter>(context),
            new TestRepository<PatientChronicCondition>(context),
            new TestRepository<PatientActiveProblem>(context),
            new TestUnitOfWork(context)
        );

        var patient = new Patient
        {
            FirstName = "Test",
            LastName = "Patient",
            DateOfBirth = DateTime.UtcNow.AddYears(-45),
            Gender = OS.Domain.Enums.Gender.Female
        };
        context.Patients.Add(patient);
        await context.SaveChangesAsync();

        var riskLevel = await riskEngine.CalculateMetabolicRiskAsync(patient.Id);
        Assert.NotNull(riskLevel);
        Assert.Contains(riskLevel, new[] { "LOW", "MEDIUM", "HIGH" });
    }

    [Fact]
    public async Task RiskEngine_Calculates_Abandonment_Risk()
    {
        await using var context = CreateContext();
        var riskEngine = new ClinicalRiskEngine(
            new TestRepository<Patient>(context),
            new TestRepository<ClinicalRiskScore>(context),
            new TestRepository<ClinicalEncounter>(context),
            new TestRepository<PatientChronicCondition>(context),
            new TestRepository<PatientActiveProblem>(context),
            new TestUnitOfWork(context)
        );

        var patient = new Patient
        {
            FirstName = "Test",
            LastName = "Patient",
            DateOfBirth = DateTime.UtcNow.AddYears(-35),
            Gender = OS.Domain.Enums.Gender.Male
        };
        context.Patients.Add(patient);
        await context.SaveChangesAsync();

        var riskLevel = await riskEngine.CalculateAbandonmentRiskAsync(patient.Id);
        Assert.NotNull(riskLevel);
        Assert.Contains(riskLevel, new[] { "LOW", "MEDIUM", "HIGH" });
    }

    [Fact]
    public async Task RiskEngine_Calculates_Surgical_Risk()
    {
        await using var context = CreateContext();
        var riskEngine = new ClinicalRiskEngine(
            new TestRepository<Patient>(context),
            new TestRepository<ClinicalRiskScore>(context),
            new TestRepository<ClinicalEncounter>(context),
            new TestRepository<PatientChronicCondition>(context),
            new TestRepository<PatientActiveProblem>(context),
            new TestUnitOfWork(context)
        );

        var patient = new Patient
        {
            FirstName = "Test",
            LastName = "Patient",
            DateOfBirth = DateTime.UtcNow.AddYears(-70),
            Gender = OS.Domain.Enums.Gender.Male
        };
        context.Patients.Add(patient);
        await context.SaveChangesAsync();

        var riskLevel = await riskEngine.CalculateSurgicalRiskAsync(patient.Id);
        Assert.NotNull(riskLevel);
        Assert.Contains(riskLevel, new[] { "LOW", "MEDIUM", "HIGH" });
    }

    [Fact]
    public async Task OutcomeTracking_Record_And_Retrieve_Outcomes()
    {
        await using var context = CreateContext();
        var outcomeService = new OutcomeTrackingService(
            new TestRepository<OutcomeMeasure>(context),
            new TestRepository<OutcomeSeries>(context),
            new TestRepository<ClinicalEncounter>(context),
            new TestRepository<SpecialtyProfile>(context),
            new TestUnitOfWork(context)
        );

        // Create outcome measure
        var measure = new OutcomeMeasure
        {
            Name = "HbA1c",
            Category = "Diabetes",
            Unit = "%",
            TargetValue = 7.0m,
            Description = "Hemoglobin A1c level"
        };
        await outcomeService.CreateOutcomeMeasureAsync(measure);

        // Record outcome
        var patientId = Guid.NewGuid();
        var series = await outcomeService.RecordOutcomeAsync(patientId, measure.Id, 7.5m, "Initial reading");
        Assert.NotNull(series);
        Assert.Equal(7.5m, series.Value);
        Assert.Equal(patientId, series.PatientId);

        // Retrieve outcome
        var outcome = await outcomeService.GetPatientOutcomeAsync(patientId, measure.Id);
        Assert.NotNull(outcome);
        Assert.Equal("HbA1c", outcome.MeasureName);
        Assert.Equal(7.5m, outcome.CurrentValue);
        Assert.Equal(7.0m, outcome.TargetValue);
    }

    [Fact]
    public async Task OutcomeTracking_Calculates_Trend()
    {
        await using var context = CreateContext();
        var outcomeService = new OutcomeTrackingService(
            new TestRepository<OutcomeMeasure>(context),
            new TestRepository<OutcomeSeries>(context),
            new TestRepository<ClinicalEncounter>(context),
            new TestRepository<SpecialtyProfile>(context),
            new TestUnitOfWork(context)
        );

        var measure = new OutcomeMeasure
        {
            Name = "Glucose",
            Category = "Diabetes",
            Unit = "mg/dL",
            TargetValue = 100m
        };
        await outcomeService.CreateOutcomeMeasureAsync(measure);

        var patientId = Guid.NewGuid();
        await outcomeService.RecordOutcomeAsync(patientId, measure.Id, 150m);
        await outcomeService.RecordOutcomeAsync(patientId, measure.Id, 140m);
        await outcomeService.RecordOutcomeAsync(patientId, measure.Id, 130m);

        var trend = await outcomeService.CalculateTrendAsync(patientId, measure.Id);
        Assert.NotNull(trend);
        Assert.Contains(trend, new[] { "Improving", "Stable", "Worsening" });
    }

    [Fact]
    public async Task PatientEngagement_Send_Notification()
    {
        await using var context = CreateContext();
        var engagementService = new PatientEngagementService(
            new TestRepository<PatientNotification>(context),
            new TestRepository<PatientTask>(context),
            new TestRepository<PatientReminder>(context),
            new TestUnitOfWork(context)
        );

        var patientId = Guid.NewGuid();
        var notification = await engagementService.SendNotificationAsync(
            patientId,
            "AppointmentReminder",
            "Reminder: Your appointment is tomorrow at 10:00 AM"
        );

        Assert.NotNull(notification);
        Assert.Equal(patientId, notification.PatientId);
        Assert.Equal("AppointmentReminder", notification.Type);
        Assert.Equal("Sent", notification.Status);
    }

    [Fact]
    public async Task PatientEngagement_Create_And_Complete_Task()
    {
        await using var context = CreateContext();
        var engagementService = new PatientEngagementService(
            new TestRepository<PatientNotification>(context),
            new TestRepository<PatientTask>(context),
            new TestRepository<PatientReminder>(context),
            new TestUnitOfWork(context)
        );

        var patientId = Guid.NewGuid();
        var task = await engagementService.CreateTaskAsync(
            patientId,
            "Complete blood work before next visit",
            DateTime.UtcNow.AddDays(7)
        );

        Assert.NotNull(task);
        Assert.False(task.Completed);

        var completedTask = await engagementService.CompleteTaskAsync(task.Id);
        Assert.True(completedTask.Completed);
        Assert.NotNull(completedTask.CompletedAt);
    }

    [Fact]
    public async Task PatientEngagement_Create_And_Send_Reminder()
    {
        await using var context = CreateContext();
        var engagementService = new PatientEngagementService(
            new TestRepository<PatientNotification>(context),
            new TestRepository<PatientTask>(context),
            new TestRepository<PatientReminder>(context),
            new TestUnitOfWork(context)
        );

        var patientId = Guid.NewGuid();
        var reminder = await engagementService.CreateReminderAsync(
            patientId,
            "Medication",
            DateTime.UtcNow.AddDays(1),
            "Take blood pressure medication at 8:00 AM"
        );

        Assert.NotNull(reminder);
        Assert.False(reminder.Sent);

        var sentReminder = await engagementService.SendReminderAsync(reminder.Id);
        Assert.True(sentReminder.Sent);
        Assert.NotNull(sentReminder.SentAt);
    }

    [Fact]
    public async Task ExecutiveAnalytics_Generates_Metrics()
    {
        await using var context = CreateContext();
        var executiveService = new ExecutiveDashboardService(
            context,
            new TestRepository<ClinicalEncounter>(context),
            new TestRepository<SurgerySchedule>(context),
            new TestRepository<Specialty>(context),
            new TestRepository<SpecialtyProfile>(context),
            new TestRepository<User>(context)
        );

        var startDate = DateTime.UtcNow.AddDays(-30);
        var endDate = DateTime.UtcNow;

        var metrics = await executiveService.GetExecutiveMetricsAsync(startDate, endDate);

        Assert.NotNull(metrics);
        Assert.NotNull(metrics.Operational);
        Assert.NotNull(metrics.Financial);
        Assert.NotNull(metrics.Productivity);
        Assert.NotNull(metrics.OperatingRoom);

        Assert.True(metrics.Operational.ConsultationsPerDay >= 0);
        Assert.True(metrics.Financial.EstimatedBilling >= 0);
        Assert.True(metrics.Productivity.AverageConsultationTime >= 0);
        Assert.True(metrics.OperatingRoom.UtilizationRate >= 0);
    }

    [Fact]
    public async Task ExecutiveAnalytics_Operational_Metrics_By_Specialty()
    {
        await using var context = CreateContext();
        var executiveService = new ExecutiveDashboardService(
            context,
            new TestRepository<ClinicalEncounter>(context),
            new TestRepository<SurgerySchedule>(context),
            new TestRepository<Specialty>(context),
            new TestRepository<SpecialtyProfile>(context),
            new TestRepository<User>(context)
        );

        // Add test specialty profile and user
        var specialtyProfile = new SpecialtyProfile
        {
            Code = "CARDIO",
            Name = "Cardiology",
            Theme = "Default",
            TemplateBindings = "{}"
        };
        context.SpecialtyProfiles.Add(specialtyProfile);

        var user = new User
        {
            Username = "DrSmith",
            Email = "drsmith@clinic.com",
            PasswordHash = "hash"
        };
        context.Users.Add(user);

        // Add test encounters
        var encounter1 = new ClinicalEncounter
        {
            PatientId = Guid.NewGuid(),
            ProviderId = user.Id,
            SpecialtyProfileId = specialtyProfile.Id,
            Status = "Completed"
        };
        var encounter2 = new ClinicalEncounter
        {
            PatientId = Guid.NewGuid(),
            ProviderId = user.Id,
            SpecialtyProfileId = specialtyProfile.Id,
            Status = "Completed"
        };
        context.ClinicalEncounters.Add(encounter1);
        context.ClinicalEncounters.Add(encounter2);
        await context.SaveChangesAsync();

        var startDate = DateTime.UtcNow.AddDays(-30);
        var endDate = DateTime.UtcNow;
        var metrics = await executiveService.GetExecutiveMetricsAsync(startDate, endDate);

        Assert.True(metrics.Operational.ConsultationsBySpecialty.ContainsKey("Cardiology"));
        Assert.Equal(2, metrics.Operational.ConsultationsBySpecialty["Cardiology"]);
        Assert.True(metrics.Operational.ConsultationsByDoctor.ContainsKey("DrSmith"));
        Assert.Equal(2, metrics.Operational.ConsultationsByDoctor["DrSmith"]);
    }

    private static ClinicDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ClinicDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new ClinicDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    private sealed class TestUnitOfWork : IUnitOfWork
    {
        private readonly ClinicDbContext _context;
        public TestUnitOfWork(ClinicDbContext context) => _context = context;

        public IRepository<OS.Domain.Entities.User> Users => new TestRepository<OS.Domain.Entities.User>(_context);
        public IRepository<OS.Domain.Entities.Patient> Patients => new TestRepository<OS.Domain.Entities.Patient>(_context);
        public IRepository<OS.Domain.Entities.Product> Products => new TestRepository<OS.Domain.Entities.Product>(_context);
        public IRepository<OS.Domain.Entities.AuditLog> AuditLogs => new TestRepository<OS.Domain.Entities.AuditLog>(_context);

        public IRepository<TEntity> Repository<TEntity>() where TEntity : class => new TestRepository<TEntity>(_context);

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => _context.SaveChangesAsync(cancellationToken);
        public Task<ITransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.FromResult<ITransaction>(new TestTransaction());
        public void Dispose() { }
        public ValueTask DisposeAsync() => default;
    }

    private sealed class TestRepository<TEntity> : IRepository<TEntity> where TEntity : class
    {
        private readonly ClinicDbContext _context;
        public TestRepository(ClinicDbContext context) => _context = context;

        public Task<TEntity?> GetByIdAsync(object id, CancellationToken cancellationToken = default) => _context.Set<TEntity>().FindAsync(new[] { id }, cancellationToken).AsTask();
        public Task<IEnumerable<TEntity>> GetAllAsync(CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<TEntity>>(_context.Set<TEntity>());
        public Task<IEnumerable<TEntity>> FindAsync(System.Linq.Expressions.Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<TEntity>>(_context.Set<TEntity>().Where(predicate));
        public Task<TEntity> AddAsync(TEntity entity) { _context.Set<TEntity>().Add(entity); return Task.FromResult(entity); }
        public Task<IEnumerable<TEntity>> AddRangeAsync(IEnumerable<TEntity> entities) { _context.Set<TEntity>().AddRange(entities); return Task.FromResult(entities); }
        public Task UpdateAsync(TEntity entity) { _context.Set<TEntity>().Update(entity); return Task.CompletedTask; }
        public Task RemoveAsync(TEntity entity) { _context.Set<TEntity>().Remove(entity); return Task.CompletedTask; }
        public Task DeleteAsync(TEntity entity) { _context.Set<TEntity>().Remove(entity); return Task.CompletedTask; }
        public Task RemoveRangeAsync(IEnumerable<TEntity> entities) { _context.Set<TEntity>().RemoveRange(entities); return Task.CompletedTask; }
        public Task<bool> ExistsAsync(System.Linq.Expressions.Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken = default) => Task.FromResult(_context.Set<TEntity>().Any(predicate));
        public Task<int> CountAsync(System.Linq.Expressions.Expression<Func<TEntity, bool>>? predicate = null, CancellationToken cancellationToken = default) => Task.FromResult(predicate == null ? _context.Set<TEntity>().Count() : _context.Set<TEntity>().Count(predicate));
    }

    private sealed class TestTransaction : ITransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Dispose() { }
        public ValueTask DisposeAsync() => default;
    }

    private sealed class TestAudit : IAuditService
    {
        public Task LogAsync(string action, string entityType, string? entityId = null, string? oldValues = null, string? newValues = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LogAuditAsync(string userId, string action, string entityType, string? entityId, string? oldValues, string? newValues, string? ipAddress = null, string? userAgent = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IEnumerable<AuditLog>> GetAuditLogsAsync(string entityType, string? entityId = null, CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<AuditLog>>(Array.Empty<AuditLog>());
        public Task LogInfoAsync(string entityType, string action, string? message = null, object? userId = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LogWarningAsync(string entityType, string action, string? message = null, object? userId = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LogErrorAsync(string entityType, string action, string? message = null, object? userId = null, Exception? exception = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LogCriticalAsync(string entityType, string action, string? message = null, object? userId = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IEnumerable<AuditLog>> GetUserAuditLogsAsync(string userId, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<AuditLog>>(Array.Empty<AuditLog>());
        public Task<IEnumerable<AuditLog>> GetRecentAuditLogsAsync(int count = 20, CancellationToken cancellationToken = default) => Task.FromResult<IEnumerable<AuditLog>>(Array.Empty<AuditLog>());
        public Task<bool> ValidateAuditLogIntegrityAsync(AuditLog auditLog) => Task.FromResult(true);
        public Task<int> PurgeOldAuditLogsAsync(int daysToKeep, CancellationToken cancellationToken = default) => Task.FromResult(0);
    }
}
