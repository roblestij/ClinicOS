using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;
using System.Security.Cryptography;
using System.Text;

namespace OS.Infrastructure.Services;

public class PharmacyService : IPharmacyService
{
    private readonly ClinicDbContext _dbContext;
    private readonly IAuditService _auditService;

    public PharmacyService(ClinicDbContext dbContext, IAuditService auditService)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
    }

    public async Task<List<MedicationInventory>> GetInventoryAsync()
    {
        return await _dbContext.MedicationInventories
            .AsNoTracking()
            .OrderBy(m => m.MedicationName)
            .ToListAsync();
    }

    public async Task<MedicationInventory?> GetMedicationByIdAsync(Guid id)
    {
        return await _dbContext.MedicationInventories.FindAsync(id);
    }

    public async Task<Guid> AddMedicationAsync(MedicationInventory medication)
    {
        _dbContext.MedicationInventories.Add(medication);
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync("PHARMACY", "ADD_MEDICATION", $"Medication added: {medication.MedicationName}", medication.Id);

        return medication.Id;
    }

    public async Task UpdateMedicationAsync(MedicationInventory medication)
    {
        _dbContext.MedicationInventories.Update(medication);
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync("PHARMACY", "UPDATE_MEDICATION", $"Medication updated: {medication.MedicationName}", medication.Id);
    }

    public async Task<IReadOnlyList<MedicationInventory>> GetExpiringInventoryAsync(DateTime untilUtc)
    {
        return await _dbContext.MedicationInventories
            .AsNoTracking()
            .Where(m => m.IsActive && m.NextExpirationDate != null && m.NextExpirationDate <= untilUtc)
            .OrderBy(m => m.NextExpirationDate)
            .ToListAsync();
    }

    public async Task<MedicationInventory> RegisterEntryAsync(Guid medicationId, int quantity, DateTime? expirationDate, string referenceDocument, Guid userId)
    {
        var medication = await LoadMedicationAsync(medicationId);
        medication.AddStock(quantity);
        if (expirationDate.HasValue && (!medication.NextExpirationDate.HasValue || expirationDate.Value < medication.NextExpirationDate.Value))
            medication.UpdateExpirationDate(expirationDate.Value);

        await AddStockMovementAsync(StockMovementType.In, quantity, referenceDocument, $"Entrada farmacia {medication.MedicationCode}", userId);
        await _dbContext.SaveChangesAsync();
        await _auditService.LogInfoAsync("PHARMACY", "STOCK_ENTRY", $"Entrada de {quantity} {medication.Unit} para {medication.MedicationName}", userId);
        return medication;
    }

    public async Task<MedicationInventory> RegisterExitAsync(Guid medicationId, int quantity, string justification, Guid userId)
    {
        var medication = await LoadMedicationAsync(medicationId);
        medication.RemoveStock(quantity);

        await AddStockMovementAsync(StockMovementType.Out, quantity, null, justification, userId);
        await _dbContext.SaveChangesAsync();
        await _auditService.LogInfoAsync("PHARMACY", "STOCK_EXIT", $"Salida de {quantity} {medication.Unit} para {medication.MedicationName}", userId);
        return medication;
    }

    public async Task<IReadOnlyList<StockMovement>> GetStockMovementsAsync(Guid? batchId = null)
    {
        var query = _dbContext.StockMovements
            .AsNoTracking()
            .Include(m => m.Batch)
            .ThenInclude(b => b!.Product)
            .AsQueryable();

        if (batchId.HasValue)
            query = query.Where(m => m.BatchId == batchId.Value);

        return await query.OrderByDescending(m => m.CreatedAt).Take(500).ToListAsync();
    }

    public async Task<List<PrescriptionDispensing>> GetDispensingHistoryAsync()
    {
        return await _dbContext.Set<PrescriptionDispensing>()
            .Include(d => d.MedicalRecord)
            .Include(d => d.Batch)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Guid> DispensePrescriptionAsync(PrescriptionDispensing dispensing, Guid userId)
    {
        if (dispensing.QuantityDispensed <= 0)
            throw new ArgumentException("La cantidad surtida debe ser mayor a cero.", nameof(dispensing));

        dispensing.PharmacistId = userId;
        dispensing.DispensedAt = DateTime.UtcNow;
        dispensing.Status = dispensing.QuantityDispensed >= dispensing.QuantityPrescribed
            ? DispensingStatus.FullyDispensed
            : DispensingStatus.PartiallyDispensed;

        _dbContext.Set<PrescriptionDispensing>().Add(dispensing);
        await AddStockMovementAsync(StockMovementType.Out, dispensing.QuantityDispensed, dispensing.MedicalRecordId.ToString(), "Dispensación de receta", userId, dispensing.BatchId);
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync("PHARMACY", "DISPENSE", $"Prescription dispensed: {dispensing.MedicalRecordId}", dispensing.Id);

        return dispensing.Id;
    }

    private async Task<MedicationInventory> LoadMedicationAsync(Guid id)
    {
        return await _dbContext.MedicationInventories.FirstOrDefaultAsync(m => m.Id == id && m.IsActive)
            ?? throw new InvalidOperationException($"No existe medicamento activo {id}.");
    }

    private async Task AddStockMovementAsync(StockMovementType type, int quantity, string? reference, string justification, Guid userId, Guid? batchId = null)
    {
        var effectiveBatchId = batchId ?? await ResolvePharmacyBatchAsync();
        var movement = new StockMovement
        {
            Id = Guid.NewGuid(),
            BatchId = effectiveBatchId,
            MovementType = type,
            Quantity = quantity,
            ReferenceDocument = reference,
            JustificationText = justification,
            OperatorId = userId,
            CreatedAt = DateTime.UtcNow
        };
        movement.MovementHash = ComputeMovementHash(movement);
        _dbContext.StockMovements.Add(movement);
    }

    private async Task<Guid> ResolvePharmacyBatchAsync()
    {
        var product = await _dbContext.WarehouseProducts.FirstOrDefaultAsync(p => p.SkuCode == "PHARMACY-GENERAL");
        if (product == null)
        {
            product = new WarehouseProduct
            {
                Id = Guid.NewGuid(),
                SkuCode = "PHARMACY-GENERAL",
                Name = "Farmacia general",
                UnitOfMeasure = "unidad",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            _dbContext.WarehouseProducts.Add(product);
        }

        var batch = await _dbContext.ProductBatches.FirstOrDefaultAsync(b => b.ProductId == product.Id && b.BatchCode == "PHARMACY-GENERAL");
        if (batch == null)
        {
            batch = new ProductBatch
            {
                Id = Guid.NewGuid(),
                ProductId = product.Id,
                BatchCode = "PHARMACY-GENERAL",
                ExpirationDate = DateTime.UtcNow.AddYears(10),
                CreatedAt = DateTime.UtcNow
            };
            _dbContext.ProductBatches.Add(batch);
        }

        return batch.Id;
    }

    private static string ComputeMovementHash(StockMovement movement)
    {
        var payload = $"{movement.Id}|{movement.BatchId}|{movement.MovementType}|{movement.Quantity}|{movement.ReferenceDocument}|{movement.OperatorId}|{movement.CreatedAt:O}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
    }
}
