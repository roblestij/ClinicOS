using Microsoft.EntityFrameworkCore;
using OS.Domain.Entities;
using OS.Infrastructure.Data;
using OS.Infrastructure.Services;
using Xunit;

namespace OS.Tests;

public class Mission075EnterpriseCompletionTests
{
    private readonly ClinicDbContext _dbContext;

    public Mission075EnterpriseCompletionTests()
    {
        var options = new DbContextOptionsBuilder<ClinicDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _dbContext = new ClinicDbContext(options);
    }

    [Fact]
    public async Task OrganizationSettings_CanBeCreatedAndRetrieved()
    {
        var service = new OrganizationSettingsService(_dbContext, new MockAuditService());
        var settings = new OrganizationSettings
        {
            CommercialName = "Test Clinic",
            LegalName = "Test Clinic LLC",
            TaxId = "TEST123",
            Address = "123 Test St",
            Phone = "555-1234",
            Email = "test@clinic.com",
            DefaultLanguage = "es",
            TimeZone = "America/Mexico_City"
        };

        var result = await service.CreateOrUpdateAsync(settings, Guid.NewGuid());
        Assert.NotNull(result);
        Assert.Equal("Test Clinic", result.CommercialName);

        var retrieved = await service.GetSettingsAsync();
        Assert.NotNull(retrieved);
        Assert.Equal("Test Clinic", retrieved.CommercialName);
    }

    [Fact]
    public async Task ConsentRecord_CanBeCreatedWithExtendedFields()
    {
        var consent = new ConsentRecord
        {
            SubjectId = Guid.NewGuid(),
            SubjectType = "Patient",
            ConsentType = ConsentType.MedicalTreatment,
            Region = "MX",
            PrivacyNoticeVersion = "1.0",
            Version = "1.0",
            AcceptedAtUtc = DateTime.UtcNow,
            AcceptedByUserId = Guid.NewGuid(),
            EvidenceHash = "hash123",
            DocumentHash = "dochash456"
        };

        _dbContext.ConsentRecords.Add(consent);
        await _dbContext.SaveChangesAsync();

        var retrieved = await _dbContext.ConsentRecords.FindAsync(consent.Id);
        Assert.NotNull(retrieved);
        Assert.Equal(ConsentType.MedicalTreatment, retrieved.ConsentType);
        Assert.Equal("1.0", retrieved.Version);
        Assert.Equal("dochash456", retrieved.DocumentHash);
    }

    [Fact]
    public async Task ClinicalSignatureService_CanSignEncounter()
    {
        var encounter = new ClinicalEncounter
        {
            PatientId = Guid.NewGuid(),
            ProviderId = Guid.NewGuid(),
            SpecialtyProfileId = Guid.NewGuid(),
            EncounterType = "Consultation",
            Status = "Active"
        };

        _dbContext.ClinicalEncounters.Add(encounter);
        await _dbContext.SaveChangesAsync();

        var service = new ClinicalSignatureService(_dbContext, new MockAuditService());
        var signed = await service.SignEncounterAsync(encounter.Id, Guid.NewGuid(), "test content");

        Assert.NotNull(signed);
        Assert.NotNull(signed.DigitalSignature);
        Assert.Contains("|", signed.DigitalSignature);
    }

    [Fact]
    public async Task SurgeryTeamRoles_IncludeAssistant()
    {
        Assert.Contains(SurgeryTeamRoles.Assistant, new[] { "ASSISTANT" });
        Assert.Contains(SurgeryTeamRoles.Surgeon, new[] { "SURGEON" });
        Assert.Contains(SurgeryTeamRoles.Anesthesiologist, new[] { "ANESTHESIOLOGIST" });
    }

    [Fact]
    public async Task RecoveryValidationService_CanValidateSystemIntegrity()
    {
        var service = new RecoveryValidationService(_dbContext);
        var result = await service.ValidateSystemIntegrityAsync();

        Assert.NotNull(result);
        Assert.NotNull(result.Errors);
        Assert.NotNull(result.Details);
    }

    [Fact]
    public async Task ClinicalTraceabilityService_CanGetPatientTimeline()
    {
        var patientId = Guid.NewGuid();
        var encounter = new ClinicalEncounter
        {
            PatientId = patientId,
            ProviderId = Guid.NewGuid(),
            SpecialtyProfileId = Guid.NewGuid(),
            EncounterType = "Consultation",
            Status = "Active"
        };

        _dbContext.ClinicalEncounters.Add(encounter);
        await _dbContext.SaveChangesAsync();

        var service = new ClinicalTraceabilityService(_dbContext);
        var timeline = await service.GetPatientTimelineAsync(patientId);

        Assert.NotNull(timeline);
        Assert.NotEmpty(timeline);
    }

    [Fact]
    public async Task EnterpriseMetrics_ClassExists()
    {
        var metrics = new OS.Application.Interfaces.EnterpriseMetrics();
        Assert.NotNull(metrics);
        Assert.Equal(0, metrics.ActivePatients);
        Assert.Equal(0, metrics.ClinicalAlerts);
        Assert.Equal(0, metrics.PendingFollowUps);
        Assert.Equal(0, metrics.ActiveUsers);
        Assert.Equal(0, metrics.AuthorizedDevices);
    }

    [Fact]
    public async Task SurgicalSchedulingService_RequiresValidTransitions()
    {
        var schedule = new SurgerySchedule
        {
            PatientId = Guid.NewGuid(),
            SurgeonId = Guid.NewGuid(),
            ScheduledDateTime = DateTime.UtcNow.AddDays(1),
            OperatingRoomNumber = "OR1",
            Status = SurgicalWorkflowStatus.Programada
        };

        _dbContext.SurgerySchedules.Add(schedule);
        await _dbContext.SaveChangesAsync();

        var service = new SurgicalSchedulingService(_dbContext, new MockAuditService());
        
        // Valid transition: Programada -> Confirmada
        await service.ConfirmAsync(schedule.Id, Guid.NewGuid());
        var updated = await _dbContext.SurgerySchedules.FindAsync(schedule.Id);
        Assert.Equal(SurgicalWorkflowStatus.Confirmada, updated.Status);
    }

    private class MockAuditService : OS.Application.Interfaces.IAuditService
    {
        public Task LogAsync(string category, string action, string? entityId, string? userId, string? details, System.Threading.CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task LogAuditAsync(string category, string action, string entityType, string? entityId, string? userId, string? details, string? ipAddress, string? userAgent, System.Threading.CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<IEnumerable<OS.Domain.Entities.AuditLog>> GetAuditLogsAsync(string category, string? entityId = null, System.Threading.CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IEnumerable<OS.Domain.Entities.AuditLog>>(new List<OS.Domain.Entities.AuditLog>());
        }

        public Task LogInfoAsync(string category, string action, string? entityId = null, object? details = null, System.Threading.CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task LogWarningAsync(string category, string action, string? entityId = null, object? details = null, System.Threading.CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task LogErrorAsync(string category, string action, string? entityId = null, object? details = null, Exception? exception = null, System.Threading.CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task LogCriticalAsync(string category, string action, string? entityId = null, object? details = null, System.Threading.CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<IEnumerable<OS.Domain.Entities.AuditLog>> GetUserAuditLogsAsync(string userId, DateTime? from = null, DateTime? to = null, System.Threading.CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IEnumerable<OS.Domain.Entities.AuditLog>>(new List<OS.Domain.Entities.AuditLog>());
        }

        public Task<IEnumerable<OS.Domain.Entities.AuditLog>> GetRecentAuditLogsAsync(int count = 100, System.Threading.CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IEnumerable<OS.Domain.Entities.AuditLog>>(new List<OS.Domain.Entities.AuditLog>());
        }

        public Task<bool> ValidateAuditLogIntegrityAsync(OS.Domain.Entities.AuditLog auditLog)
        {
            return Task.FromResult(true);
        }

        public Task<int> PurgeOldAuditLogsAsync(int daysToKeep, System.Threading.CancellationToken cancellationToken = default)
        {
            return Task.FromResult(0);
        }
    }

    private class MockRepository<T> : OS.Domain.Interfaces.IRepository<T> where T : class
    {
        public Task<T> AddAsync(T entity)
        {
            return Task.FromResult(entity);
        }

        public Task<IEnumerable<T>> AddRangeAsync(IEnumerable<T> entities)
        {
            return Task.FromResult(entities);
        }

        public Task UpdateAsync(T entity)
        {
            return Task.CompletedTask;
        }

        public Task DeleteAsync(T entity)
        {
            return Task.CompletedTask;
        }

        public Task<T?> GetByIdAsync(Guid id)
        {
            return Task.FromResult<T?>(default(T));
        }

        public Task<IEnumerable<T>> GetAllAsync()
        {
            return Task.FromResult<IEnumerable<T>>(new List<T>());
        }

        public Task<IEnumerable<T>> FindAsync(System.Linq.Expressions.Expression<Func<T, bool>> predicate)
        {
            return Task.FromResult<IEnumerable<T>>(new List<T>());
        }

        public Task<int> CountAsync(System.Linq.Expressions.Expression<Func<T, bool>>? predicate = null)
        {
            return Task.FromResult(0);
        }

        public Task<bool> ExistsAsync(System.Linq.Expressions.Expression<Func<T, bool>> predicate)
        {
            return Task.FromResult(false);
        }
    }
}
