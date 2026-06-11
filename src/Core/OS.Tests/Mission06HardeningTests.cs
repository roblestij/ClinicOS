using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;
using OS.Infrastructure.Services;
using Xunit;

namespace OS.Tests;

/// <summary>
/// Integration tests for Mission 06.1 Hardening
/// Covers Risk Engine, Outcome Tracking, Executive Analytics, Marketplace, EF Persistence
/// </summary>
public class Mission06HardeningTests : IDisposable
{
    private readonly ClinicDbContext _context;

    public Mission06HardeningTests()
    {
        var options = new DbContextOptionsBuilder<ClinicDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new ClinicDbContext(options);
        _context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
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

    [Fact]
    public async Task RiskEngine_Integration_WithRealClinicalEntities()
    {
        // Arrange
        var patient = new Patient
        {
            FirstName = "Test",
            LastName = "Patient",
            DateOfBirth = DateTime.UtcNow.AddYears(-50),
            Gender = OS.Domain.Enums.Gender.Male
        };
        _context.Patients.Add(patient);

        var chronicCondition = new PatientChronicCondition
        {
            PatientId = patient.Id,
            Diagnosis = "Hypertension",
            Status = "Active",
            OnsetDate = DateTime.UtcNow.AddYears(-5)
        };
        _context.PatientChronicConditions.Add(chronicCondition);

        var activeProblem = new PatientActiveProblem
        {
            PatientId = patient.Id,
            Problem = "Diabetes",
            Status = "Active",
            Priority = "High"
        };
        _context.PatientActiveProblems.Add(activeProblem);

        await _context.SaveChangesAsync();

        var riskEngine = new ClinicalRiskEngine(
            new TestRepository<Patient>(_context),
            new TestRepository<ClinicalRiskScore>(_context),
            new TestRepository<ClinicalEncounter>(_context),
            new TestRepository<PatientChronicCondition>(_context),
            new TestRepository<PatientActiveProblem>(_context),
            new TestUnitOfWork(_context)
        );

        // Act
        var assessment = await riskEngine.AssessPatientRiskAsync(patient.Id);

        // Assert
        Assert.NotNull(assessment);
        Assert.Equal(patient.Id, assessment.PatientId);
        Assert.Contains(assessment.CardiovascularRisk, new[] { "LOW", "MEDIUM", "HIGH" });
        Assert.Contains(assessment.MetabolicRisk, new[] { "LOW", "MEDIUM", "HIGH" });
    }

    [Fact]
    public async Task OutcomeTracking_Integration_WithRealEntities()
    {
        // Arrange
        var patient = new Patient
        {
            FirstName = "Test",
            LastName = "Patient",
            DateOfBirth = DateTime.UtcNow.AddYears(-40),
            Gender = OS.Domain.Enums.Gender.Female
        };
        _context.Patients.Add(patient);

        var specialtyProfile = new SpecialtyProfile
        {
            Code = "DIAB",
            Name = "Diabetes",
            Theme = "Default",
            TemplateBindings = "{}"
        };
        _context.SpecialtyProfiles.Add(specialtyProfile);

        var encounter = new ClinicalEncounter
        {
            PatientId = patient.Id,
            ProviderId = Guid.NewGuid(),
            SpecialtyProfileId = specialtyProfile.Id,
            Status = "Completed"
        };
        _context.ClinicalEncounters.Add(encounter);

        var measure = new OutcomeMeasure
        {
            Name = "HbA1c",
            Category = "Diabetes",
            Unit = "%",
            TargetValue = 7.0m
        };
        _context.OutcomeMeasures.Add(measure);

        await _context.SaveChangesAsync();

        var outcomeService = new OutcomeTrackingService(
            new TestRepository<OutcomeMeasure>(_context),
            new TestRepository<OutcomeSeries>(_context),
            new TestRepository<ClinicalEncounter>(_context),
            new TestRepository<SpecialtyProfile>(_context),
            new TestUnitOfWork(_context)
        );

        // Act
        var outcome = await outcomeService.GetPatientOutcomeAsync(patient.Id, measure.Id);

        // Assert
        Assert.NotNull(outcome);
        Assert.Equal(patient.Id, outcome.PatientId);
        Assert.Equal("HbA1c", outcome.MeasureName);
        Assert.Equal(7.0m, outcome.TargetValue);
        Assert.NotNull(outcome.ClinicalStatus);
    }

    [Fact]
    public async Task ExecutiveAnalytics_Integration_WithRealData()
    {
        // Arrange
        var specialtyProfile = new SpecialtyProfile
        {
            Code = "CARDIO",
            Name = "Cardiology",
            Theme = "Default",
            TemplateBindings = "{}"
        };
        _context.SpecialtyProfiles.Add(specialtyProfile);

        var user = new User
        {
            Username = "DrSmith",
            Email = "drsmith@clinic.com",
            PasswordHash = "hash"
        };
        _context.Users.Add(user);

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
        _context.ClinicalEncounters.Add(encounter1);
        _context.ClinicalEncounters.Add(encounter2);

        await _context.SaveChangesAsync();

        var executiveService = new ExecutiveDashboardService(
            _context,
            new TestRepository<ClinicalEncounter>(_context),
            new TestRepository<SurgerySchedule>(_context),
            new TestRepository<Specialty>(_context),
            new TestRepository<SpecialtyProfile>(_context),
            new TestRepository<User>(_context)
        );

        // Act
        var startDate = DateTime.UtcNow.AddDays(-30);
        var endDate = DateTime.UtcNow;
        var metrics = await executiveService.GetExecutiveMetricsAsync(startDate, endDate);

        // Assert
        Assert.NotNull(metrics);
        Assert.NotNull(metrics.Operational);
        Assert.NotNull(metrics.Financial);
        Assert.Equal(2, metrics.Operational.ConsultationsBySpecialty["Cardiology"]);
        Assert.Equal(2, metrics.Operational.ConsultationsByDoctor["DrSmith"]);
        Assert.Equal("Financial information not available - billing module not implemented", metrics.Financial.Message);
    }

    [Fact]
    public async Task Marketplace_Validation_WithRealRules()
    {
        // Arrange
        var marketplaceService = new SpecialtyMarketplaceService(
            new TestRepository<SpecialtyProfile>(_context),
            new TestRepository<SpecialtyPackage>(_context),
            new TestUnitOfWork(_context)
        );

        var validPackage = new SpecialtyPackage
        {
            Name = "Cardiology Package",
            SpecialtyCode = "CARDIO",
            Version = "1.0.0",
            Description = "Cardiology specialty package",
            RuntimeDefinitionJson = """{"theme":"Default","enabledWidgets":[]}""",
            ClinicalTemplatesJson = "{}",
            ValidationRulesJson = "{}",
            CdsRulesJson = "{}"
        };

        var invalidPackage = new SpecialtyPackage
        {
            Name = "Invalid Package",
            SpecialtyCode = "INVALID",
            Version = "invalid", // Invalid version format
            Description = "Invalid package",
            RuntimeDefinitionJson = "{}", // Missing required fields
            ClinicalTemplatesJson = "{}",
            ValidationRulesJson = "{}",
            CdsRulesJson = "{}"
        };

        // Act
        var validResult = await marketplaceService.ValidatePackageAsync(validPackage);
        var invalidResult = await marketplaceService.ValidatePackageAsync(invalidPackage);

        // Assert
        Assert.True(validResult);
        Assert.False(invalidResult);
    }

    [Fact]
    public async Task EF_Persistence_NewEntities()
    {
        // Arrange
        var specialtyPackage = new SpecialtyPackage
        {
            Name = "Test Package",
            SpecialtyCode = "TEST",
            Version = "1.0.0",
            RuntimeDefinitionJson = """{"theme":"Default","enabledWidgets":[]}""",
            ClinicalTemplatesJson = "{}",
            ValidationRulesJson = "{}",
            CdsRulesJson = "{}"
        };

        var clinicalRiskScore = new ClinicalRiskScore
        {
            PatientId = Guid.NewGuid(),
            RiskType = "Cardiovascular",
            RiskLevel = "MEDIUM",
            Score = 50m,
            Factors = "{}"
        };

        var outcomeMeasure = new OutcomeMeasure
        {
            Name = "Glucose",
            Category = "Diabetes",
            Unit = "mg/dL",
            TargetValue = 100m
        };

        // Act
        _context.SpecialtyPackages.Add(specialtyPackage);
        _context.ClinicalRiskScores.Add(clinicalRiskScore);
        _context.OutcomeMeasures.Add(outcomeMeasure);
        await _context.SaveChangesAsync();

        // Assert
        var savedPackage = await _context.SpecialtyPackages.FindAsync(specialtyPackage.Id);
        var savedRiskScore = await _context.ClinicalRiskScores.FindAsync(clinicalRiskScore.Id);
        var savedMeasure = await _context.OutcomeMeasures.FindAsync(outcomeMeasure.Id);

        Assert.NotNull(savedPackage);
        Assert.Equal("Test Package", savedPackage.Name);
        Assert.NotNull(savedRiskScore);
        Assert.Equal("Cardiovascular", savedRiskScore.RiskType);
        Assert.NotNull(savedMeasure);
        Assert.Equal("Glucose", savedMeasure.Name);
    }

    [Fact]
    public async Task PatientNotification_Task_Reminder_Persistence()
    {
        // Arrange
        var patientId = Guid.NewGuid();

        var notification = new PatientNotification
        {
            PatientId = patientId,
            Type = "AppointmentReminder",
            Message = "Appointment tomorrow",
            Status = "Pending"
        };

        var task = new PatientTask
        {
            PatientId = patientId,
            Description = "Complete lab work",
            DueDate = DateTime.UtcNow.AddDays(7)
        };

        var reminder = new PatientReminder
        {
            PatientId = patientId,
            ReminderType = "Medication",
            ScheduledAt = DateTime.UtcNow.AddDays(1),
            Details = "Take medication daily"
        };

        // Act
        _context.PatientNotifications.Add(notification);
        _context.PatientTasks.Add(task);
        _context.PatientReminders.Add(reminder);
        await _context.SaveChangesAsync();

        // Assert
        var savedNotification = await _context.PatientNotifications.FindAsync(notification.Id);
        var savedTask = await _context.PatientTasks.FindAsync(task.Id);
        var savedReminder = await _context.PatientReminders.FindAsync(reminder.Id);

        Assert.NotNull(savedNotification);
        Assert.Equal("AppointmentReminder", savedNotification.Type);
        Assert.NotNull(savedTask);
        Assert.Equal("Complete lab work", savedTask.Description);
        Assert.NotNull(savedReminder);
        Assert.Equal("Medication", savedReminder.ReminderType);
    }
}
