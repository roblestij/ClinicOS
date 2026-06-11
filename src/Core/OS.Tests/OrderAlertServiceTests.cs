using OS.Domain.Entities;
using FluentAssertions;

public class OrderAlertServiceTests
{
    [Fact]
    public void OrderAlert_Constructor_ShouldInitializeProperties()
    {
        // Arrange & Act
        var alert = new OrderAlert
        {
            OrderType = "Prescription",
            OrderId = Guid.NewGuid(),
            SourceModule = "Pharmacy",
            TargetModule = "Inventory",
            Message = "Test alert message",
            HwidHash = "test-hwid-hash",
            CreatedByUserId = Guid.NewGuid(),
            CreatedByUserName = "TestUser",
            Status = "Pending",
            Priority = "Normal",
            CreatedAt = DateTime.UtcNow
        };

        // Assert
        alert.OrderType.Should().Be("Prescription");
        alert.OrderId.Should().NotBeEmpty();
        alert.SourceModule.Should().Be("Pharmacy");
        alert.TargetModule.Should().Be("Inventory");
        alert.Message.Should().Be("Test alert message");
        alert.Status.Should().Be("Pending");
        alert.Priority.Should().Be("Normal");
        alert.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void OrderTag_Constructor_ShouldInitializeProperties()
    {
        // Arrange & Act
        var tag = new OrderTag
        {
            Name = "Urgent",
            Color = "#FF0000",
            Description = "High priority tag",
            TagType = "Priority",
            IsSystemTag = false
        };

        // Assert
        tag.Name.Should().Be("Urgent");
        tag.Color.Should().Be("#FF0000");
        tag.Description.Should().Be("High priority tag");
        tag.TagType.Should().Be("Priority");
        tag.IsSystemTag.Should().BeFalse();
    }

    [Fact]
    public void ServiceCatalog_Constructor_ShouldInitializeProperties()
    {
        // Arrange & Act
        var service = new ServiceCatalog
        {
            HwidHash = "test-hwid-hash",
            Name = "Lab Test",
            Code = "LAB001",
            Description = "Laboratory test",
            ServiceType = "Diagnostic",
            BasePrice = 50.00m,
            Currency = "USD",
            IsActive = true,
            RequiresAuthorization = false,
            Unit = "Test",
            TaxRate = 0.16m,
            Category = "Laboratory"
        };

        // Assert
        service.Name.Should().Be("Lab Test");
        service.Code.Should().Be("LAB001");
        service.BasePrice.Should().Be(50.00m);
        service.IsActive.Should().BeTrue();
        service.TaxRate.Should().Be(0.16m);
    }

    [Fact]
    public void ConsultorioBilling_Constructor_ShouldInitializeProperties()
    {
        // Arrange & Act
        var billing = new ConsultorioBilling
        {
            HwidHash = "test-hwid-hash",
            OrderId = Guid.NewGuid(),
            OrderType = "Study",
            ServiceCatalogId = Guid.NewGuid(),
            Quantity = 2,
            UnitPrice = 50.00m,
            Discount = 0,
            BillingStatus = "Pending",
            CreatedAt = DateTime.UtcNow
        };

        // Assert
        billing.HwidHash.Should().Be("test-hwid-hash");
        billing.OrderId.Should().NotBeEmpty();
        billing.OrderType.Should().Be("Study");
        billing.Quantity.Should().Be(2);
        billing.UnitPrice.Should().Be(50.00m);
        billing.BillingStatus.Should().Be("Pending");
    }
}
