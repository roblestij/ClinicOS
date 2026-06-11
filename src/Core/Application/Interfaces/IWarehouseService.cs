using OS.Application.DTOs;
using OS.Domain.Entities;

namespace OS.Application.Interfaces;

public interface IWarehouseService
{
    Task<StockMovement> CreateStockMovementAsync(CreateStockMovementDto dto, Guid userId);
    Task<InventoryIntegrityResult> VerifyInventoryIntegrityAsync();
}

public class InventoryIntegrityResult
{
    public bool IsIntegrityValid { get; set; }
    public string? Message { get; set; }
}
