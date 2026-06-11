using System;
using Microsoft.EntityFrameworkCore;
using OS.Infrastructure.Data;
using OS.Infrastructure.Services;
using OS.Domain.Entities;
using Xunit;

namespace OS.Tests
{
    public class SurgicalSchedulingTests
    {
        [Fact]
        public async Task Prevents_OperatingRoom_DoubleBooking()
        {
            var options = new DbContextOptionsBuilder<ClinicDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            await using var context = new ClinicDbContext(options);
            var svc = new SurgicalSchedulingService(context, new TestAuditService());

            var s1 = new SurgerySchedule { PatientId = Guid.NewGuid(), SurgeonId = Guid.NewGuid(), ScheduledDateTime = DateTime.UtcNow.AddDays(1), OperatingRoomNumber = "OR1" };
            await svc.CreateAsync(s1, Guid.NewGuid());

            var s2 = new SurgerySchedule { PatientId = Guid.NewGuid(), SurgeonId = Guid.NewGuid(), ScheduledDateTime = s1.ScheduledDateTime.AddMinutes(30), OperatingRoomNumber = "OR1" };
            await Assert.ThrowsAsync<InvalidOperationException>(() => svc.CreateAsync(s2, Guid.NewGuid()));
        }

        [Fact]
        public async Task GetSchedulesByDateAsync_Returns_Scheduled_Surgeries_For_Date()
        {
            var options = new DbContextOptionsBuilder<ClinicDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            await using var context = new ClinicDbContext(options);
            var svc = new SurgicalSchedulingService(context, new TestAuditService());

            var schedule1 = new SurgerySchedule { PatientId = Guid.NewGuid(), SurgeonId = Guid.NewGuid(), ScheduledDateTime = DateTime.UtcNow.Date.AddHours(9), OperatingRoomNumber = "OR1" };
            var schedule2 = new SurgerySchedule { PatientId = Guid.NewGuid(), SurgeonId = Guid.NewGuid(), ScheduledDateTime = DateTime.UtcNow.Date.AddDays(1).AddHours(10), OperatingRoomNumber = "OR2" };
            await svc.CreateAsync(schedule1, Guid.NewGuid());
            await svc.CreateAsync(schedule2, Guid.NewGuid());

            var todaysSchedules = await svc.GetSchedulesByDateAsync(DateTime.UtcNow.Date);

            Assert.Single(todaysSchedules);
            Assert.Equal("OR1", Assert.Single(todaysSchedules).OperatingRoomNumber);
        }

        private class TestAuditService : OS.Application.Interfaces.IAuditService
        {
            public System.Threading.Tasks.Task LogAsync(string action, string entityType, string? entityId = null, string? oldValues = null, string? newValues = null, System.Threading.CancellationToken cancellationToken = default) => System.Threading.Tasks.Task.CompletedTask;
            public System.Threading.Tasks.Task LogAuditAsync(string userId, string action, string entityType, string? entityId, string? oldValues, string? newValues, string? ipAddress = null, string? userAgent = null, System.Threading.CancellationToken cancellationToken = default) => System.Threading.Tasks.Task.CompletedTask;
            public System.Threading.Tasks.Task<IEnumerable<OS.Domain.Entities.AuditLog>> GetAuditLogsAsync(string entityType, string? entityId = null, System.Threading.CancellationToken cancellationToken = default) => System.Threading.Tasks.Task.FromResult<IEnumerable<OS.Domain.Entities.AuditLog>>(Array.Empty<OS.Domain.Entities.AuditLog>());
            public System.Threading.Tasks.Task LogInfoAsync(string entityType, string action, string? message = null, object? userId = null, System.Threading.CancellationToken cancellationToken = default) => System.Threading.Tasks.Task.CompletedTask;
            public System.Threading.Tasks.Task LogWarningAsync(string entityType, string action, string? message = null, object? userId = null, System.Threading.CancellationToken cancellationToken = default) => System.Threading.Tasks.Task.CompletedTask;
            public System.Threading.Tasks.Task LogErrorAsync(string entityType, string action, string? message = null, object? userId = null, System.Exception? exception = null, System.Threading.CancellationToken cancellationToken = default) => System.Threading.Tasks.Task.CompletedTask;
            public System.Threading.Tasks.Task LogCriticalAsync(string entityType, string action, string? message = null, object? userId = null, System.Threading.CancellationToken cancellationToken = default) => System.Threading.Tasks.Task.CompletedTask;
            public System.Threading.Tasks.Task<IEnumerable<OS.Domain.Entities.AuditLog>> GetUserAuditLogsAsync(string userId, DateTime? startDate = null, DateTime? endDate = null, System.Threading.CancellationToken cancellationToken = default) => System.Threading.Tasks.Task.FromResult<IEnumerable<OS.Domain.Entities.AuditLog>>(Array.Empty<OS.Domain.Entities.AuditLog>());
            public System.Threading.Tasks.Task<IEnumerable<OS.Domain.Entities.AuditLog>> GetRecentAuditLogsAsync(int count = 20, System.Threading.CancellationToken cancellationToken = default) => System.Threading.Tasks.Task.FromResult<IEnumerable<OS.Domain.Entities.AuditLog>>(Array.Empty<OS.Domain.Entities.AuditLog>());
            public System.Threading.Tasks.Task<bool> ValidateAuditLogIntegrityAsync(OS.Domain.Entities.AuditLog auditLog) => System.Threading.Tasks.Task.FromResult(true);
            public System.Threading.Tasks.Task<int> PurgeOldAuditLogsAsync(int daysToKeep, System.Threading.CancellationToken cancellationToken = default) => System.Threading.Tasks.Task.FromResult(0);
        }
    }
}
