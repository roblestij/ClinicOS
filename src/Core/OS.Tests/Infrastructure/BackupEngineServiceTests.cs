using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using OS.Application.Interfaces;
using OS.Infrastructure.Backup;

namespace OS.Tests.Infrastructure;

public class BackupEngineServiceTests : IDisposable
{
    private readonly string _backupDirectory;

    public BackupEngineServiceTests()
    {
        _backupDirectory = Path.Combine(Path.GetTempPath(), "ClinicOS_BackupEngineTest_" + Guid.NewGuid().ToString("N"));
    }

    [Fact]
    public async Task StartAsync_WithAutomaticBackupsEnabled_StartsScheduledBackupAndCleansOldBackups()
    {
        var backupMock = new Mock<IBackupService>(MockBehavior.Loose);
        backupMock.Setup(x => x.CleanupOldBackupsAsync(_backupDirectory, It.IsAny<int>())).ReturnsAsync(2);

        var scheduledBackupMock = new Mock<IScheduledBackupService>(MockBehavior.Loose);
        scheduledBackupMock.Setup(x => x.Start(It.IsAny<TimeSpan>(), BackupStorageLocation.LocalDisk, _backupDirectory));

        var auditMock = new Mock<IAuditService>(MockBehavior.Loose);
        auditMock.Setup(x => x.LogInfoAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<object?>(), It.IsAny<System.Threading.CancellationToken>())).Returns(Task.CompletedTask);
        auditMock.Setup(x => x.LogWarningAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<object?>(), It.IsAny<System.Threading.CancellationToken>())).Returns(Task.CompletedTask);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Backup:EnableAutomaticBackups"] = "true",
                ["Backup:BackupDirectory"] = _backupDirectory,
                ["Backup:BackupLocation"] = "LocalDisk",
                ["Backup:BackupIntervalHours"] = "24",
                ["Backup:RetentionDays"] = "30"
            })
            .Build();

        var engine = new BackupEngineService(backupMock.Object, scheduledBackupMock.Object, auditMock.Object, configuration);

        await engine.StartAsync();

        Directory.Exists(_backupDirectory).Should().BeTrue();
        backupMock.Verify(x => x.CleanupOldBackupsAsync(_backupDirectory, 30), Times.Once);
        scheduledBackupMock.Verify(x => x.Start(It.IsAny<TimeSpan>(), BackupStorageLocation.LocalDisk, _backupDirectory), Times.Once);
    }

    [Fact]
    public async Task ExecuteBackupNowAsync_UsesScheduledBackupServiceResult()
    {
        var backupMock = new Mock<IBackupService>(MockBehavior.Loose);
        var backupResult = new OS.Infrastructure.Backup.BackupResult
        {
            Success = true,
            BackupFilePath = Path.Combine(_backupDirectory, "test.clinicbak"),
            BackupTime = DateTime.UtcNow,
            Checksum = "abc",
            FileSizeBytes = 123
        };

        var scheduledBackupMock = new Mock<IScheduledBackupService>(MockBehavior.Loose);
        scheduledBackupMock.Setup(x => x.ExecuteBackupNowAsync()).ReturnsAsync(backupResult);

        var auditMock = new Mock<IAuditService>(MockBehavior.Loose);
        auditMock.Setup(x => x.LogInfoAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<object?>(), It.IsAny<System.Threading.CancellationToken>())).Returns(Task.CompletedTask);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Backup:EnableAutomaticBackups"] = "true",
                ["Backup:BackupDirectory"] = _backupDirectory,
                ["Backup:BackupLocation"] = "LocalDisk",
                ["Backup:BackupIntervalHours"] = "24",
                ["Backup:RetentionDays"] = "30"
            })
            .Build();

        var engine = new BackupEngineService(backupMock.Object, scheduledBackupMock.Object, auditMock.Object, configuration);

        var result = await engine.ExecuteBackupNowAsync();

        result.Should().BeEquivalentTo(backupResult);
        scheduledBackupMock.Verify(x => x.ExecuteBackupNowAsync(), Times.Once);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_backupDirectory))
                Directory.Delete(_backupDirectory, recursive: true);
        }
        catch { }
    }
}
