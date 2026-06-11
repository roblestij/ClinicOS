using OS.Domain.Entities;
using FluentAssertions;

public class ImmutableAuditServiceTests
{
    [Fact]
    public void ImmutableAuditLog_Constructor_ShouldInitializeProperties()
    {
        // Arrange & Act
        var auditLog = new ImmutableAuditLog
        {
            ActionType = "Access",
            UserId = Guid.NewGuid(),
            UserName = "TestUser",
            HwidHash = "test-hwid-hash",
            Module = "Patient",
            EntityType = "Patient",
            EntityId = Guid.NewGuid(),
            EventData = "{}",
            Timestamp = DateTime.UtcNow
        };

        // Assert
        auditLog.ActionType.Should().Be("Access");
        auditLog.UserId.Should().NotBeEmpty();
        auditLog.UserName.Should().Be("TestUser");
        auditLog.HwidHash.Should().Be("test-hwid-hash");
        auditLog.Timestamp.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void AccessAuditRecord_Constructor_ShouldInitializeProperties()
    {
        // Arrange & Act
        var accessRecord = new AccessAuditRecord
        {
            UserId = Guid.NewGuid(),
            UserName = "TestUser",
            HwidHash = "test-hwid-hash",
            Module = "Patient",
            EntityType = "Patient",
            EntityId = Guid.NewGuid(),
            ViewName = "PatientDetails",
            AccessType = "Read",
            IpAddress = "127.0.0.1",
            AccessStartTime = DateTime.UtcNow
        };

        // Assert
        accessRecord.UserId.Should().NotBeEmpty();
        accessRecord.UserName.Should().Be("TestUser");
        accessRecord.HwidHash.Should().Be("test-hwid-hash");
        accessRecord.Module.Should().Be("Patient");
        accessRecord.AccessType.Should().Be("Read");
        accessRecord.AccessStartTime.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void PrintAuditRecord_Constructor_ShouldInitializeProperties()
    {
        // Arrange & Act
        var printRecord = new PrintAuditRecord
        {
            UserId = Guid.NewGuid(),
            UserName = "TestUser",
            HwidHash = "test-hwid-hash",
            Module = "Prescription",
            EntityType = "Prescription",
            EntityId = Guid.NewGuid(),
            DocumentName = "Prescription_001",
            DocumentType = "Prescription",
            Copies = 1,
            PrintTimestamp = DateTime.UtcNow
        };

        // Assert
        printRecord.UserId.Should().NotBeEmpty();
        printRecord.UserName.Should().Be("TestUser");
        printRecord.HwidHash.Should().Be("test-hwid-hash");
        printRecord.DocumentName.Should().Be("Prescription_001");
        printRecord.DocumentType.Should().Be("Prescription");
        printRecord.Copies.Should().Be(1);
        printRecord.PrintTimestamp.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }
}
