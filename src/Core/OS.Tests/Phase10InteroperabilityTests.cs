using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Interoperability;
using OS.Infrastructure.Configuration;
using OS.Infrastructure.Data;
using OS.Infrastructure.Interoperability;
using OS.Infrastructure.Security;
using Xunit;

namespace OS.Tests;

public class Phase10InteroperabilityTests
{
    [Fact]
    public async Task InteroperabilityAdminService_Persists_Configuration_And_Lists_Messages()
    {
        await using var context = CreateContext();
        var gateway = new InteroperabilityGateway(context, new TestAudit());
        var admin = new InteroperabilityAdminService(context, gateway, new TestAudit());
        var userId = Guid.NewGuid();

        await admin.SaveConfigurationAsync(new InteropEndpointConfiguration
        {
            Protocol = InteropProtocols.Hl7V2,
            EndpointUrl = "mllp://localhost:2575",
            IsEnabled = true,
            ApplicationEntity = "CLINICOS"
        }, userId);

        var configs = await admin.GetConfigurationsAsync();
        Assert.Contains(configs, c => c.Protocol == InteropProtocols.Hl7V2 && c.IsEnabled);

        await admin.TestHl7Async("ADT^A01", "MSH|^~\\&|ClinicOS|", userId);
        var messages = await admin.GetRecentMessagesAsync(10);
        Assert.NotEmpty(messages);
        Assert.Contains(messages, m => m.Protocol == InteropProtocols.Hl7V2);
    }

    [Fact]
    public async Task InteroperabilityAdminService_Blocks_Test_When_Protocol_Disabled()
    {
        await using var context = CreateContext();
        var gateway = new InteroperabilityGateway(context, new TestAudit());
        var admin = new InteroperabilityAdminService(context, gateway, new TestAudit());
        var userId = Guid.NewGuid();

        await admin.SaveConfigurationAsync(new InteropEndpointConfiguration
        {
            Protocol = InteropProtocols.FhirR4,
            IsEnabled = false
        }, userId);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            admin.TestFhirExportAsync("Patient", "{\"resourceType\":\"Patient\",\"id\":\"x\"}", userId));
    }

    [Fact]
    public void Edition_And_Navigation_Gate_Expose_Interoperability_Admin()
    {
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_EDITION", "LanAdmin");
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_MODE", "Lan");

        var deployment = new DeploymentModeService(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        var access = new EditionAccessService(deployment);
        var nav = new NavigationEditionGate(deployment);

        Assert.True(deployment.Capabilities.AllowsInteroperabilityAdmin);
        Assert.True(access.CanAccessModule(ModuleCode.Interoperability, PermissionLevel.Admin));
        Assert.True(nav.CanNavigate("InteroperabilityAdmin"));

        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_EDITION", null);
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_MODE", null);
    }

    [Fact]
    public async Task Gateway_GetRecentEnvelopes_Returns_Newest_First()
    {
        await using var context = CreateContext();
        var gateway = new InteroperabilityGateway(context, new TestAudit());

        await gateway.SendHl7V2Async("ADT^A01", "MSH|^~\\&|A|");
        await Task.Delay(5);
        await gateway.ExportFhirR4Async("Patient", "{\"resourceType\":\"Patient\",\"id\":\"1\"}");

        var recent = await gateway.GetRecentEnvelopesAsync(1);
        Assert.Single(recent);
        Assert.Equal(InteropProtocols.FhirR4, recent[0].Protocol);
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
