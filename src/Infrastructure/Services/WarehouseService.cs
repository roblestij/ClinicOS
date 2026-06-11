using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OS.Domain.Entities;
using OS.Application.Interfaces;
using OS.Infrastructure.Data;
using OS.Application.DTOs;

namespace OS.Infrastructure.Services
{
    public class WarehouseService : IWarehouseService
    {
        private readonly ClinicDbContext _dbContext;
        private readonly IAuditService _auditService;

        public WarehouseService(ClinicDbContext dbContext, IAuditService auditService)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
            _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
        }

        public async Task<StockMovement> CreateStockMovementAsync(CreateStockMovementDto dto, Guid userId)
        {
            var lastMovement = await _dbContext.StockMovements
                .OrderBy(m => m.CreatedAt)
                .LastOrDefaultAsync();

            string prevHash = lastMovement?.MovementHash ?? "GENESIS";
            
            var movement = new StockMovement
            {
                Id = Guid.NewGuid(),
                BatchId = dto.BatchId,
                MovementType = dto.MovementType,
                Quantity = dto.Quantity,
                JustificationText = dto.JustificationText,
                ReferenceDocument = dto.ReferenceDocument,
                OperatorId = userId,
                CreatedAt = DateTime.UtcNow
            };

            movement.MovementHash = ComputeHash(movement, prevHash);
            
            _dbContext.StockMovements.Add(movement);
            await _dbContext.SaveChangesAsync();
            
            await _auditService.LogAsync(
                "CREATE",
                nameof(StockMovement),
                movement.Id.ToString(),
                null,
                $"MovementType: {movement.MovementType}, Quantity: {movement.Quantity}, BatchId: {movement.BatchId}, OperatorId: {userId}");
            
            return movement;
        }

        public async Task<InventoryIntegrityResult> VerifyInventoryIntegrityAsync()
        {
            // Verificación de integridad de inventario
            var movements = await _dbContext.StockMovements
                .OrderBy(m => m.CreatedAt)
                .ToListAsync();

            string prevHash = "GENESIS";
            foreach (var movement in movements)
            {
                string expectedHash = ComputeHash(movement, prevHash);
                if (movement.MovementHash != expectedHash)
                {
                    return new InventoryIntegrityResult { IsIntegrityValid = false, Message = "Inventory integrity compromised" };
                }
                prevHash = movement.MovementHash;
            }

            return new InventoryIntegrityResult { IsIntegrityValid = true };
        }

        private string ComputeHash(StockMovement movement, string prevHash)
        {
            using var sha256 = SHA256.Create();
            string data = $"{movement.Id}|{movement.BatchId}|{movement.MovementType}|{movement.Quantity}|{movement.JustificationText}|{movement.ReferenceDocument}|{movement.OperatorId}|{prevHash}";
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(data));
            return Convert.ToBase64String(bytes);
        }
    }
}
