using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using OS.Application.DTOs;
using OS.Application.Interfaces;
using OS.Application.Services;
using OS.Core.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Enums;
using Xunit;

namespace OS.Tests;

public class AuthServiceLoginFlowTests
{
    [Fact]
    public async Task LoginAsync_BlocksWhenLicenseIsInvalidOrHwIdNotAuthorized()
    {
        var mockUnitOfWork = new Mock<OS.Application.Interfaces.IUnitOfWork>();
        var mockUserRepository = new Mock<OS.Application.Interfaces.IRepository<User>>();
        var mockAuditService = new Mock<OS.Application.Interfaces.IAuditService>();
        var mockComplianceManager = new Mock<IComplianceManager>();
        var mockAccessPolicy = new Mock<OS.Domain.Interfaces.IRuntimeAccessPolicy>();
        var mockReadOnlyModeService = new Mock<IReadOnlyModeService>();
        var mockLicenseService = new Mock<OS.Domain.Interfaces.ILicenseService>();
        var mockAuthorizedPersonnelService = new Mock<IAuthorizedPersonnelService>();
        var mockSecondaryNodeAuthService = new Mock<ISecondaryNodeAuthenticationService>();

        var passwordHasher = new OS.Infrastructure.Security.PasswordHashingService();
        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = "admin",
            Email = "admin@clinic.local",
            PasswordHash = passwordHasher.HashPassword("password"),
            Role = "ADMIN",
            IsActive = true
        };

        mockUnitOfWork.Setup(u => u.Repository<User>()).Returns(mockUserRepository.Object);
        mockUserRepository
            .Setup(r => r.FindAsync(It.IsAny<Expression<Func<User, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { user });

        mockAuthorizedPersonnelService.Setup(s => s.AnyAsync()).ReturnsAsync(true);
        mockAuthorizedPersonnelService.Setup(s => s.ValidateUserAuthorizationAsync(user.Id)).ReturnsAsync(true);

        mockReadOnlyModeService.Setup(s => s.RequiresLicense).Returns(true);
        mockSecondaryNodeAuthService.Setup(s => s.AuthenticateNodeAsync()).ReturnsAsync(new NodeAuthenticationResult
        {
            IsAuthorized = false,
            DenialReason = "HWID no autorizado",
            MachineFingerprintHash = "ABC123"
        });

        var authService = new AuthService(
            mockUnitOfWork.Object,
            mockAuditService.Object,
            mockComplianceManager.Object,
            mockAccessPolicy.Object,
            mockReadOnlyModeService.Object,
            mockLicenseService.Object,
            mockAuthorizedPersonnelService.Object,
            mockSecondaryNodeAuthService.Object);

        var result = await authService.LoginAsync(new LoginDto
        {
            Username = "admin",
            Password = "password"
        });

        Assert.False(result.Success);
        Assert.Contains("HWID no autorizado", result.Error, StringComparison.OrdinalIgnoreCase);
        mockAuditService.Verify(a => a.LogAsync(
            It.Is<string>(s => s == "LOGIN_BLOCKED"),
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string?>(),
            It.Is<string>(m => m.Contains("HWID no autorizado")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_AllowsAuthorizedPersonnelLoginWhenLicenseValidAndAdminExists()
    {
        var passwordHasher = new OS.Infrastructure.Security.PasswordHashingService();
        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = "admin",
            Email = "admin@clinic.local",
            PasswordHash = passwordHasher.HashPassword("P@ssw0rd!"),
            Role = "ADMIN",
            IsActive = true
        };

        var mockUnitOfWork = new Mock<OS.Application.Interfaces.IUnitOfWork>();
        var mockUserRepository = new Mock<OS.Application.Interfaces.IRepository<User>>();
        var mockAuditService = new Mock<OS.Application.Interfaces.IAuditService>();
        var mockComplianceManager = new Mock<IComplianceManager>();
        var mockAccessPolicy = new Mock<OS.Domain.Interfaces.IRuntimeAccessPolicy>();
        var mockReadOnlyModeService = new Mock<IReadOnlyModeService>();
        var mockLicenseService = new Mock<OS.Domain.Interfaces.ILicenseService>();
        var mockAuthorizedPersonnelService = new Mock<IAuthorizedPersonnelService>();

        mockUnitOfWork.Setup(u => u.Repository<User>()).Returns(mockUserRepository.Object);
        mockUserRepository
            .Setup(r => r.FindAsync(It.IsAny<Expression<Func<User, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { user });
        mockUserRepository.Setup(r => r.UpdateAsync(It.IsAny<User>())).Returns(Task.CompletedTask);
        mockUnitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var mockSecondaryNodeAuthService = new Mock<ISecondaryNodeAuthenticationService>();

        mockReadOnlyModeService.Setup(s => s.RequiresLicense).Returns(true);
        mockLicenseService.Setup(s => s.ValidateCurrentMachineAsync(null)).ReturnsAsync(new LicenseInfo
        {
            Status = LicenseStatus.Active,
            AccessLevel = DataAccessLevel.ReadWrite,
            StatusReason = "Active license"
        });
        mockSecondaryNodeAuthService.Setup(s => s.AuthenticateNodeAsync()).ReturnsAsync(new NodeAuthenticationResult
        {
            IsAuthorized = true,
            MachineFingerprintHash = "AUTHORIZED_HWID"
        });

        mockAuthorizedPersonnelService.Setup(s => s.AnyAsync()).ReturnsAsync(true);
        mockAuthorizedPersonnelService.Setup(s => s.ValidateUserAuthorizationAsync(user.Id)).ReturnsAsync(true);
        mockComplianceManager.Setup(c => c.AutoLogoutMinutes).Returns(30);
        mockAccessPolicy.Setup(a => a.IsReadOnly).Returns(false);

        var authService = new AuthService(
            mockUnitOfWork.Object,
            mockAuditService.Object,
            mockComplianceManager.Object,
            mockAccessPolicy.Object,
            mockReadOnlyModeService.Object,
            mockLicenseService.Object,
            mockAuthorizedPersonnelService.Object,
            mockSecondaryNodeAuthService.Object);

        var result = await authService.LoginAsync(new LoginDto
        {
            Username = "admin",
            Password = "P@ssw0rd!"
        });

        Assert.True(result.Success);
        Assert.NotNull(result.User);
        Assert.Equal(user.Id, result.User!.Id);
        mockUserRepository.Verify(r => r.UpdateAsync(It.Is<User>(u => u.Id == user.Id)), Times.Once);
        mockAuditService.Verify(a => a.LogAsync("LOGIN_SUCCESS", "User", user.Id.ToString(), null, null, It.IsAny<CancellationToken>()), Times.Once);
    }
}
