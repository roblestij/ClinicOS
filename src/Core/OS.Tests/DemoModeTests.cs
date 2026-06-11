using Xunit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using OS.Infrastructure.Configuration;
using OS.Infrastructure.Security;
using OS.Infrastructure.Data;
using OS.Application.Interfaces;
using OS.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace OS.Tests;

/// <summary>
/// Automated tests for Demo mode functionality.
/// Validates that Demo mode works correctly without license, with read-only restrictions,
/// proper data seeding, and audit logging.
/// </summary>
public class DemoModeTests
{
    #region DeploymentModeService Tests

    [Fact]
    public void DeploymentModeService_WithEnvironmentVariable_Demo_ReturnsDemoMode()
    {
        // Arrange
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_MODE", "Demo");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DeploymentMode"] = "Standalone"
            })
            .Build();

        // Act
        var service = new DeploymentModeService(configuration);

        // Assert
        Assert.Equal(DeploymentMode.Demo, service.CurrentMode);
        Assert.True(service.IsDemo);
        Assert.False(service.Capabilities.RequiresLicense);
        Assert.False(service.Capabilities.RequiresHWID);
        Assert.False(service.Capabilities.AllowsWriteOperations);

        // Cleanup
        Environment.SetEnvironmentVariable("CLINICOS_DEPLOYMENT_MODE", null);
    }

    [Fact]
    public void DeploymentModeService_WithAppSetting_Demo_ReturnsDemoMode()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DeploymentMode"] = "Demo"
            })
            .Build();

        // Act
        var service = new DeploymentModeService(configuration);

        // Assert
        Assert.Equal(DeploymentMode.Demo, service.CurrentMode);
        Assert.True(service.IsDemo);
        Assert.False(service.Capabilities.RequiresLicense);
        Assert.False(service.Capabilities.RequiresHWID);
        Assert.False(service.Capabilities.AllowsWriteOperations);
    }

    [Fact]
    public void DeploymentModeService_WithStandaloneMode_ReturnsCorrectCapabilities()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DeploymentMode"] = "Standalone"
            })
            .Build();

        // Act
        var service = new DeploymentModeService(configuration);

        // Assert
        Assert.Equal(DeploymentMode.Standalone, service.CurrentMode);
        Assert.True(service.IsStandalone);
        Assert.True(service.Capabilities.RequiresLicense);
        Assert.True(service.Capabilities.RequiresHWID);
        Assert.True(service.Capabilities.AllowsWriteOperations);
    }

    [Fact]
    public void DeploymentModeService_DemoMode_AllowsWriteOperationsIsFalse()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DeploymentMode"] = "Demo"
            })
            .Build();

        // Act
        var service = new DeploymentModeService(configuration);

        // Assert
        Assert.False(service.Capabilities.AllowsWriteOperations);
        Assert.False(service.Capabilities.SupportsLan);
        Assert.False(service.Capabilities.SupportsUserProvisioning);
        Assert.False(service.Capabilities.SupportsCentralServer);
    }

    #endregion

    #region ReadOnlyModeService Tests

    [Fact]
    public void ReadOnlyModeService_DemoMode_IsReadOnlyModeReturnsTrue()
    {
        // Arrange
        var mockRuntimePolicy = new Mock<IRuntimeAccessPolicy>();
        mockRuntimePolicy.Setup(p => p.IsReadOnly).Returns(false);
        mockRuntimePolicy.Setup(p => p.Reason).Returns("License active");

        var mockDeploymentMode = new Mock<IDeploymentModeService>();
        mockDeploymentMode.Setup(d => d.IsDemo).Returns(true);
        var demoCapabilities = new OS.Infrastructure.Configuration.DeploymentCapabilities
        {
            RequiresLicense = false,
            RequiresHWID = false,
            AllowsWriteOperations = false,
            SupportsLan = false,
            SupportsUserProvisioning = false,
            SupportsCentralServer = false
        };
        mockDeploymentMode.Setup(d => d.Capabilities).Returns(demoCapabilities);

        var mockServiceProvider = new Mock<IServiceProvider>();

        // Act
        var service = new ReadOnlyModeService(mockRuntimePolicy.Object, mockDeploymentMode.Object, mockServiceProvider.Object);

        // Assert
        Assert.True(service.IsReadOnlyMode);
        Assert.Contains("Demo mode", service.Reason);
    }

    [Fact]
    public void ReadOnlyModeService_DemoMode_ReasonIndicatesDemoMode()
    {
        // Arrange
        var mockRuntimePolicy = new Mock<IRuntimeAccessPolicy>();
        mockRuntimePolicy.Setup(p => p.IsReadOnly).Returns(false);
        mockRuntimePolicy.Setup(p => p.Reason).Returns("License active");

        var mockDeploymentMode = new Mock<IDeploymentModeService>();
        mockDeploymentMode.Setup(d => d.IsDemo).Returns(true);
        var demoCapabilities = new OS.Infrastructure.Configuration.DeploymentCapabilities
        {
            RequiresLicense = false,
            RequiresHWID = false,
            AllowsWriteOperations = false,
            SupportsLan = false,
            SupportsUserProvisioning = false,
            SupportsCentralServer = false
        };
        mockDeploymentMode.Setup(d => d.Capabilities).Returns(demoCapabilities);

        var mockServiceProvider = new Mock<IServiceProvider>();

        // Act
        var service = new ReadOnlyModeService(mockRuntimePolicy.Object, mockDeploymentMode.Object, mockServiceProvider.Object);

        // Assert
        Assert.Equal("Demo mode (legacy): Write operations are not permitted in demonstration mode.", service.Reason);
    }

    [Fact]
    public async Task ReadOnlyModeService_LogDemoWriteBlocked_LogsToAudit()
    {
        // Arrange
        var mockRuntimePolicy = new Mock<IRuntimeAccessPolicy>();
        mockRuntimePolicy.Setup(p => p.IsReadOnly).Returns(false);

        var mockDeploymentMode = new Mock<IDeploymentModeService>();
        mockDeploymentMode.Setup(d => d.IsDemo).Returns(true);
        var demoCapabilities = new OS.Infrastructure.Configuration.DeploymentCapabilities
        {
            RequiresLicense = false,
            RequiresHWID = false,
            AllowsWriteOperations = false,
            SupportsLan = false,
            SupportsUserProvisioning = false,
            SupportsCentralServer = false
        };
        mockDeploymentMode.Setup(d => d.Capabilities).Returns(demoCapabilities);

        var mockAuditService = new Mock<OS.Application.Interfaces.IAuditService>();
        mockAuditService.Setup(a => a.LogInfoAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var mockServiceProvider = new Mock<IServiceProvider>();
        mockServiceProvider.Setup(sp => sp.GetService(typeof(OS.Application.Interfaces.IAuditService)))
            .Returns(mockAuditService.Object);

        // Act
        var service = new ReadOnlyModeService(mockRuntimePolicy.Object, mockDeploymentMode.Object, mockServiceProvider.Object);
        await service.LogWriteBlockedAsync("PatientCreate", "Attempted to create patient in Demo mode");

        // Assert
        mockAuditService.Verify(a => a.LogInfoAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.Is<string>(s => s.Contains("PatientCreate")),
            It.IsAny<object>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region DemoDataSeeder Tests

    [Fact]
    public async Task DemoDataSeeder_WhenNotInDemoMode_DoesNotSeed()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ClinicDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var context = new ClinicDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var mockDeploymentMode = new Mock<IDeploymentModeService>();
        mockDeploymentMode.Setup(d => d.IsDemo).Returns(false);

        var mockPasswordHashing = new Mock<IPasswordHashingService>();
        mockPasswordHashing.Setup(p => p.HashPassword(It.IsAny<string>())).Returns("hashed_password");

        var seeder = new DemoDataSeeder(context, mockDeploymentMode.Object, mockPasswordHashing.Object);

        // Act
        await seeder.SeedIfEmptyAsync();

        // Assert
        Assert.Empty(await context.Patients.ToListAsync());
        Assert.Empty(await context.Users.ToListAsync());
    }

    [Fact]
    public async Task DemoDataSeeder_WhenInDemoMode_SeedsFictitiousData()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ClinicDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var context = new ClinicDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var mockDeploymentMode = new Mock<IDeploymentModeService>();
        mockDeploymentMode.Setup(d => d.IsDemo).Returns(true);

        var mockPasswordHashing = new Mock<IPasswordHashingService>();
        mockPasswordHashing.Setup(p => p.HashPassword(It.IsAny<string>())).Returns("hashed_password");

        var seeder = new DemoDataSeeder(context, mockDeploymentMode.Object, mockPasswordHashing.Object);

        // Act
        await seeder.SeedIfEmptyAsync();

        // Assert
        var patients = await context.Patients.ToListAsync();
        var users = await context.Users.ToListAsync();
        var specialties = await context.Specialties.ToListAsync();
        var medications = await context.MedicationInventories.ToListAsync();

        Assert.NotEmpty(patients);
        Assert.NotEmpty(users);
        Assert.NotEmpty(specialties);
        Assert.NotEmpty(medications);

        // Verify data is fictitious (contains "DEMO" in cedula)
        Assert.All(patients, p => Assert.Contains("DEMO", p.Cedula ?? ""));
    }

    [Fact]
    public async Task DemoDataSeeder_WhenDataExists_DoesNotReseed()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ClinicDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var context = new ClinicDbContext(options);
        await context.Database.EnsureCreatedAsync();

        // Add existing patient
        context.Patients.Add(new OS.Domain.Entities.Patient
        {
            FirstName = "Existing",
            LastName = "Patient",
            DateOfBirth = DateTime.UtcNow.AddYears(-30),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var mockDeploymentMode = new Mock<IDeploymentModeService>();
        mockDeploymentMode.Setup(d => d.IsDemo).Returns(true);

        var mockPasswordHashing = new Mock<IPasswordHashingService>();
        mockPasswordHashing.Setup(p => p.HashPassword(It.IsAny<string>())).Returns("hashed_password");

        var seeder = new DemoDataSeeder(context, mockDeploymentMode.Object, mockPasswordHashing.Object);

        // Act
        await seeder.SeedIfEmptyAsync();

        // Assert
        var patients = await context.Patients.ToListAsync();
        Assert.Single(patients); // Only the existing patient
        Assert.Equal("Existing", patients[0].FirstName);
    }

    [Fact]
    public async Task DemoDataSeeder_SeedsCorrectNumberOfEntities()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ClinicDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        using var context = new ClinicDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var mockDeploymentMode = new Mock<IDeploymentModeService>();
        mockDeploymentMode.Setup(d => d.IsDemo).Returns(true);

        var mockPasswordHashing = new Mock<IPasswordHashingService>();
        mockPasswordHashing.Setup(p => p.HashPassword(It.IsAny<string>())).Returns("hashed_password");

        var seeder = new DemoDataSeeder(context, mockDeploymentMode.Object, mockPasswordHashing.Object);

        // Act
        await seeder.SeedIfEmptyAsync();

        // Assert
        var patients = await context.Patients.ToListAsync();
        var users = await context.Users.ToListAsync();
        var specialties = await context.Specialties.ToListAsync();
        var medications = await context.MedicationInventories.ToListAsync();

        Assert.Equal(5, patients.Count); // 5 demo patients
        Assert.Equal(4, users.Count); // 4 demo users
        Assert.Equal(5, specialties.Count); // 5 demo specialties
        Assert.Equal(5, medications.Count); // 5 demo medications
    }

    #endregion

    #region Integration Tests

    [Fact]
    public void DemoMode_FullIntegration_NoLicenseRequired()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DeploymentMode"] = "Demo"
            })
            .Build();

        var deploymentService = new DeploymentModeService(configuration);

        // Act & Assert
        Assert.False(deploymentService.Capabilities.RequiresLicense);
        Assert.False(deploymentService.Capabilities.RequiresHWID);
        Assert.True(deploymentService.IsDemo);
    }

    [Fact]
    public void DemoMode_FullIntegration_WriteOperationsBlocked()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DeploymentMode"] = "Demo"
            })
            .Build();

        var deploymentService = new DeploymentModeService(configuration);
        var mockRuntimePolicy = new Mock<IRuntimeAccessPolicy>();
        mockRuntimePolicy.Setup(p => p.IsReadOnly).Returns(false);

        var mockServiceProvider = new Mock<IServiceProvider>();
        var readOnlyService = new ReadOnlyModeService(mockRuntimePolicy.Object, deploymentService, mockServiceProvider.Object);

        // Act & Assert
        Assert.True(readOnlyService.IsReadOnlyMode);
        Assert.Contains("emo", readOnlyService.Reason);
    }

    #endregion
}
