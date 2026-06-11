using OS.Domain.Entities;

namespace OS.Application.Interfaces;

public interface IPharmacyService
{
    Task<List<MedicationInventory>> GetInventoryAsync();
    Task<MedicationInventory?> GetMedicationByIdAsync(Guid id);
    Task<Guid> AddMedicationAsync(MedicationInventory medication);
    Task UpdateMedicationAsync(MedicationInventory medication);
    Task<IReadOnlyList<MedicationInventory>> GetExpiringInventoryAsync(DateTime untilUtc);
    Task<MedicationInventory> RegisterEntryAsync(Guid medicationId, int quantity, DateTime? expirationDate, string referenceDocument, Guid userId);
    Task<MedicationInventory> RegisterExitAsync(Guid medicationId, int quantity, string justification, Guid userId);
    Task<IReadOnlyList<StockMovement>> GetStockMovementsAsync(Guid? batchId = null);
    Task<List<PrescriptionDispensing>> GetDispensingHistoryAsync();
    Task<Guid> DispensePrescriptionAsync(PrescriptionDispensing dispensing, Guid userId);
}
