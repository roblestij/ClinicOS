using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;
using Xunit;

namespace OS.Tests;

/// <summary>
/// Integration tests for Mission 07 Enterprise Readiness
/// Validates existing enterprise infrastructure without creating new bounded contexts
/// </summary>
public class Mission07EnterpriseReadinessTests : IDisposable
{
    private readonly ClinicDbContext _context;

    public Mission07EnterpriseReadinessTests()
    {
        var options = new DbContextOptionsBuilder<ClinicDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new ClinicDbContext(options);
        _context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    [Fact]
    public async Task Inventory_MedicationInventory_ExistsAndFunctional()
    {
        // Arrange
        var inventory = new MedicationInventory
        {
            MedicationCode = "MED001",
            MedicationName = "Test Medication",
            Concentration = "500mg",
            DosageForm = "Tablet",
            CurrentStock = 100,
            MinStock = 20,
            MaxStock = 200,
            Unit = "unidades",
            UnitPrice = 10.50m,
            NextExpirationDate = DateTime.UtcNow.AddDays(90)
        };

        // Act
        _context.MedicationInventories.Add(inventory);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.MedicationInventories.FindAsync(inventory.Id);
        Assert.NotNull(saved);
        Assert.Equal("MED001", saved.MedicationCode);
        Assert.True(saved.IsLowStock == false);
        Assert.True(saved.IsExpiringSoon == false);
    }

    [Fact]
    public async Task Inventory_Product_ExistsAndFunctional()
    {
        // Arrange
        var product = new Product
        {
            Code = "PRD001",
            Name = "Test Product",
            Price = 25.00m,
            Cost = 15.00m,
            StockQuantity = 50,
            MinStockLevel = 10
        };

        // Act
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.Products.FindAsync(product.Id);
        Assert.NotNull(saved);
        Assert.Equal("PRD001", saved.Code);
        Assert.Equal(10.00m, saved.Margin);
        Assert.True(saved.IsLowStock == false);
    }

    [Fact]
    public async Task Billing_Invoice_ExistsAndFunctional()
    {
        // Arrange
        var invoice = new Invoice
        {
            PatientId = Guid.NewGuid(),
            Date = DateTime.UtcNow,
            TotalAmount = 100.00m,
            Status = OS.Domain.Enums.InvoiceStatus.Pending
        };

        // Act
        _context.Invoices.Add(invoice);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.Invoices.FindAsync(invoice.Id);
        Assert.NotNull(saved);
        Assert.Equal(100.00m, saved.TotalAmount);
        Assert.Equal(OS.Domain.Enums.InvoiceStatus.Pending, saved.Status);
    }

    [Fact]
    public async Task Billing_AccountReceivable_ExistsAndFunctional()
    {
        // Arrange
        var invoice = new Invoice
        {
            PatientId = Guid.NewGuid(),
            Date = DateTime.UtcNow,
            TotalAmount = 100.00m,
            Status = OS.Domain.Enums.InvoiceStatus.Pending
        };
        _context.Invoices.Add(invoice);
        await _context.SaveChangesAsync();

        var ar = new AccountReceivable
        {
            PatientId = invoice.PatientId,
            InvoiceId = invoice.Id,
            Amount = 100.00m,
            DueDate = DateTime.UtcNow.AddDays(30)
        };

        // Act
        _context.AccountReceivables.Add(ar);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.AccountReceivables.FindAsync(ar.Id);
        Assert.NotNull(saved);
        Assert.Equal(100.00m, saved.Amount);
        Assert.Equal(AccountReceivableStatus.Pending, saved.Status);
    }

    [Fact]
    public async Task Identity_ClinicalEncounter_HasSignatureAndAuditTrail()
    {
        // Arrange
        var encounter = new ClinicalEncounter
        {
            PatientId = Guid.NewGuid(),
            ProviderId = Guid.NewGuid(),
            DigitalSignature = "test_signature_hash",
            AuditTrail = "{}"
        };

        // Act
        _context.ClinicalEncounters.Add(encounter);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.ClinicalEncounters.FindAsync(encounter.Id);
        Assert.NotNull(saved);
        Assert.Equal("test_signature_hash", saved.DigitalSignature);
        Assert.Equal("{}", saved.AuditTrail);
    }

    [Fact]
    public async Task Consent_ConsentRecord_ExistsAndFunctional()
    {
        // Arrange
        var consent = new ConsentRecord
        {
            SubjectId = Guid.NewGuid(),
            SubjectType = "Patient",
            Region = "MX",
            PrivacyNoticeVersion = "1.0",
            AcceptedAtUtc = DateTime.UtcNow,
            EvidenceHash = "hash123"
        };

        // Act
        _context.ConsentRecords.Add(consent);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.ConsentRecords.FindAsync(consent.Id);
        Assert.NotNull(saved);
        Assert.Equal("Patient", saved.SubjectType);
        Assert.Equal("1.0", saved.PrivacyNoticeVersion);
        Assert.Null(saved.RevokedAtUtc);
    }

    [Fact]
    public async Task Security_AuditLog_ExistsAndFunctional()
    {
        // Arrange
        var auditLog = new AuditLog("CREATE", "Patient", Guid.NewGuid());

        // Act
        _context.AuditLogs.Add(auditLog);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.AuditLogs.FindAsync(auditLog.Id);
        Assert.NotNull(saved);
        Assert.Equal("CREATE", saved.Action);
        Assert.Equal("Patient", saved.EntityType);
        Assert.True(saved.ValidateIntegrity(saved.Hash));
    }

    [Fact]
    public async Task Security_ImmutableAuditLog_ExistsAndFunctional()
    {
        // Arrange
        var immutableLog = new ImmutableAuditLog
        {
            ContentHash = "content_hash_123",
            ActionType = "DATA_CHANGE",
            EntityType = "Patient",
            UserId = Guid.NewGuid()
        };

        // Act
        _context.ImmutableAuditLogs.Add(immutableLog);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.ImmutableAuditLogs.FindAsync(immutableLog.Id);
        Assert.NotNull(saved);
        Assert.Equal("content_hash_123", saved.ContentHash);
        Assert.Equal("DATA_CHANGE", saved.ActionType);
    }

    [Fact]
    public async Task Security_AccessLog_ExistsAndFunctional()
    {
        // Arrange
        var accessLog = new AccessLog
        {
            UserId = Guid.NewGuid(),
            Resource = "Patient",
            Action = "READ",
            Granted = true,
            IpAddress = "192.168.1.1",
            AttemptAt = DateTime.UtcNow
        };

        // Act
        _context.AccessLogs.Add(accessLog);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.AccessLogs.FindAsync(accessLog.Id);
        Assert.NotNull(saved);
        Assert.Equal("Patient", saved.Resource);
        Assert.True(saved.Granted);
    }

    [Fact]
    public async Task Security_HardwareBinding_ExistsAndFunctional()
    {
        // Arrange
        var hardwareBinding = new OS.Domain.Entities.HardwareBinding
        {
            HardwareId = "HWID123",
            LicenseId = Guid.NewGuid(),
            BindingDate = DateTime.UtcNow
        };

        // Act
        _context.HardwareBindings.Add(hardwareBinding);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.HardwareBindings.FindAsync(hardwareBinding.Id);
        Assert.NotNull(saved);
        Assert.Equal("HWID123", saved.HardwareId);
    }

    [Fact]
    public async Task Security_AuthorizedPersonnel_ExistsAndFunctional()
    {
        // Arrange
        var personnel = new AuthorizedPersonnel
        {
            UserId = Guid.NewGuid(),
            EmployeeNumber = "EMP001",
            Department = "Cardiology",
            Position = "Doctor",
            HireDate = DateTime.UtcNow,
            Status = PersonnelStatus.Active
        };

        // Act
        _context.AuthorizedPersonnel.Add(personnel);
        await _context.SaveChangesAsync();

        // Assert
        var saved = await _context.AuthorizedPersonnel.FindAsync(personnel.Id);
        Assert.NotNull(saved);
        Assert.Equal("EMP001", saved.EmployeeNumber);
        Assert.True(saved.IsActive);
    }
}
