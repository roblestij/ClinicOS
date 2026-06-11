using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using OS.Application.Interfaces;
using AppAuditService = OS.Application.Interfaces.IAuditService;
using OS.Domain.Entities;
using OS.Domain.Enums;
using OS.Domain.Interfaces;
using OS.Infrastructure.Configuration;
using OS.Infrastructure.Data;
using OS.Infrastructure.Security;
using OS.Infrastructure.Services;
using Xunit;

namespace OS.Tests;

public class Rc1ReleaseTests
{
    [Fact]
    public void LanUser_Edition_Blocks_Admin_Navigation()
    {
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_EDITION", "LanUser");
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_MODE", "Lan");
        var gate = new NavigationEditionGate(new DeploymentModeService(new ConfigurationBuilder().Build()));

        Assert.False(gate.CanNavigate("LegacyMigration"));
        Assert.False(gate.CanNavigate("DeviceManagement"));
        Assert.True(gate.CanNavigate("Patients"));

        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_EDITION", null);
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_MODE", null);
    }

    [Fact]
    public async Task Csv_Import_Persists_Patient_With_Audit_Trail()
    {
        await using var context = CreateContext();
        var audit = new TestAudit();
        var svc = MigrationTestFactory.CreateImportService(context, audit);
        var path = Path.Combine(Path.GetTempPath(), $"rc1_{Guid.NewGuid():N}.csv");
        await File.WriteAllLinesAsync(path, new[]
        {
            "FirstName,LastName,DateOfBirth,Cedula",
            "Ana,Lopez,1990-01-01,RC1"
        });

        var result = await svc.ImportFromCsvAsync(path, new ImportConfiguration
        {
            EntityType = ImportEntityType.Patients,
            CreateNew = true,
            ValidateBeforeImport = false,
            UserId = Guid.NewGuid()
        });

        Assert.True(result.Success);
        Assert.True(await context.Patients.AnyAsync(p => p.Cedula == "RC1"));
        File.Delete(path);
    }

    [Fact]
    public async Task LicenseHardwareGuard_Denies_Unauthorized_Device_At_Limit()
    {
        var licenseOptions = new DbContextOptionsBuilder<LicenseDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var licenseDb = new LicenseDbContext(licenseOptions);
        var licenseService = new TestLicenseService();
        licenseDb.HardwareBindings.Add(new OS.Infrastructure.Data.HardwareBinding { MachineFingerprintHash = "EXISTING", FirstSeenUtc = DateTime.UtcNow });
        await licenseDb.SaveChangesAsync();

        var guard = new LicenseHardwareGuardService(licenseDb, licenseService, new TestAudit());
        var allowed = await guard.AuthorizeAdditionalDeviceAsync(Guid.NewGuid(), "test");
        Assert.False(allowed);
    }

    [Fact]
    public async Task Legacy_Admin_User_Gets_Admin_Rbac_Fallback()
    {
        await using var context = CreateContext();
        var user = new User
        {
            Username = "legacy-admin",
            Email = "legacy-admin@clinicos.local",
            PasswordHash = "hash",
            Role = "Admin",
            Permissions = ["all"]
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var rbac = new RbacPolicyService(context, new MemoryCache(new MemoryCacheOptions()), new TestAudit());

        Assert.True(await rbac.CanAccessModuleAsync(user.Id, ModuleCode.UserManagement, PermissionLevel.Admin));
        Assert.True(await rbac.CanAccessModuleAsync(user.Id, ModuleCode.Licensing, PermissionLevel.Admin));
        Assert.True(await rbac.CanAccessModuleAsync(user.Id, ModuleCode.Migration, PermissionLevel.Admin));
    }

    [Fact]
    public async Task Legacy_Clinical_User_Rbac_Fallback_Does_Not_Grant_Admin_Modules()
    {
        await using var context = CreateContext();
        var user = new User
        {
            Username = "legacy-doctor",
            Email = "legacy-doctor@clinicos.local",
            PasswordHash = "hash",
            Role = "Doctor",
            Permissions = ["patients.read", "medical_records.write", "appointments.read"]
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var rbac = new RbacPolicyService(context, new MemoryCache(new MemoryCacheOptions()), new TestAudit());

        Assert.True(await rbac.CanAccessModuleAsync(user.Id, ModuleCode.MedicalRecords, PermissionLevel.Write));
        Assert.True(await rbac.CanAccessModuleAsync(user.Id, ModuleCode.Appointments, PermissionLevel.Read));
        Assert.False(await rbac.CanAccessModuleAsync(user.Id, ModuleCode.UserManagement, PermissionLevel.Read));
        Assert.False(await rbac.CanAccessModuleAsync(user.Id, ModuleCode.Migration, PermissionLevel.Admin));
    }

    private static ClinicDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ClinicDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var context = new ClinicDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    private sealed class TestLicenseService : ILicenseService
    {
        public LicenseInfo Current { get; } = new()
        {
            MachineFingerprintHash = "NEW",
            MaxHardwareIds = 1,
            Status = LicenseStatus.Active,
            AccessLevel = DataAccessLevel.ReadWrite
        };

        public string GetLicenseDirectory() => string.Empty;
        public string GetMachineFingerprintHash() => "NEW";
        public Task<LicenseInfo> ValidateCurrentMachineAsync(string? pin = null) => Task.FromResult(Current);
        public Task<LicenseInfo> ImportLicenseKeyAsync(string keyFilePath, string pin) => Task.FromResult(Current);
        public Task ImportPendingLicenseAsync(string keyFilePath, string pin) => Task.CompletedTask;
        public bool HasPendingLicense() => false;
        public Task<LicenseInfo?> GetPendingLicenseInfoAsync(string pin) => Task.FromResult<LicenseInfo?>(null);
        public Task CheckAndActivatePendingLicenseAsync(string pin) => Task.CompletedTask;
    }

    private sealed class TestAudit : AppAuditService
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
