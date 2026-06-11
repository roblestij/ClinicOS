using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using OS.Application.Interfaces;
using OS.Infrastructure.Health;

namespace OS.Tests.Infrastructure;

public class HealthMonitorServiceTests
{
    [Fact]
    public async Task StartAsync_WhenAllServicesHealthy_SetsOverallStatusHealthy()
    {
        var healthResults = new List<HealthCheckResult>
        {
            new HealthCheckResult
            {
                IsHealthy = true,
                ServiceName = "PostgreSQL",
                Status = "Healthy",
                HealthStatus = HealthStatusLevel.Healthy,
                CheckedAt = DateTime.UtcNow
            }
        };

        var healthCheckMock = new Mock<IHealthCheckService>(MockBehavior.Loose);
        healthCheckMock.Setup(x => x.CheckAllServicesAsync()).ReturnsAsync(healthResults);

        var auditMock = new Mock<IAuditService>(MockBehavior.Loose);
        auditMock.Setup(x => x.LogInfoAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        auditMock.Setup(x => x.LogErrorAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<object?>(), It.IsAny<Exception?>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["HealthMonitor:IntervalMinutes"] = "1"
            })
            .Build();

        var service = new HealthMonitorService(healthCheckMock.Object, auditMock.Object, configuration);

        await service.StartAsync(CancellationToken.None);

        var currentStatus = await service.GetCurrentHealthStatusAsync();

        currentStatus.OverallStatus.Should().Be(HealthStatusLevel.Healthy);
        currentStatus.ServiceResults.Should().BeEquivalentTo(healthResults);
        currentStatus.Summary.Should().Contain("operativos");

        healthCheckMock.Verify(x => x.CheckAllServicesAsync(), Times.Once);
    }

    [Fact]
    public async Task StartAsync_WhenAnyServiceCritical_SetsOverallStatusCriticalAndLogsError()
    {
        var healthResults = new List<HealthCheckResult>
        {
            new HealthCheckResult
            {
                IsHealthy = false,
                ServiceName = "PostgreSQL",
                Status = "Critical",
                HealthStatus = HealthStatusLevel.Critical,
                ErrorMessage = "No se puede conectar a PostgreSQL",
                CheckedAt = DateTime.UtcNow
            }
        };

        var healthCheckMock = new Mock<IHealthCheckService>(MockBehavior.Loose);
        healthCheckMock.Setup(x => x.CheckAllServicesAsync()).ReturnsAsync(healthResults);

        var auditMock = new Mock<IAuditService>(MockBehavior.Loose);
        auditMock.Setup(x => x.LogInfoAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<object?>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        auditMock.Setup(x => x.LogErrorAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<object?>(), It.IsAny<Exception?>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["HealthMonitor:IntervalMinutes"] = "1"
            })
            .Build();

        var service = new HealthMonitorService(healthCheckMock.Object, auditMock.Object, configuration);

        await service.StartAsync(CancellationToken.None);

        var currentStatus = await service.GetCurrentHealthStatusAsync();

        currentStatus.OverallStatus.Should().Be(HealthStatusLevel.Critical);
        currentStatus.ServiceResults.Should().BeEquivalentTo(healthResults);
        currentStatus.Message.Should().Contain("No se puede conectar");

        auditMock.Verify(x => x.LogErrorAsync("HEALTH", "HEALTH_CRITICAL", It.IsAny<string?>(), null, null, It.IsAny<CancellationToken>()), Times.Once);
    }
}
