using OS.Domain.Entities;

namespace OS.Application.DTOs
{
    public class CreateStockMovementDto
    {
        public Guid BatchId { get; set; }
        public StockMovementType MovementType { get; set; }
        public int Quantity { get; set; }
        public string JustificationText { get; set; } = string.Empty;
        public string ReferenceDocument { get; set; } = string.Empty;
    }
}
