using System;
using System.Collections.Generic;
using OS.Domain.Enums;

namespace OS.Domain.Entities
{
    public class PurchaseOrder
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid SupplierId { get; set; }
        public string SupplierName { get; set; } = string.Empty;
        public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Pending;
        public DateTime ExpectedDeliveryDate { get; set; }
        public DateTime? ReceivedDate { get; set; }
        public ICollection<PurchaseOrderItem> Items { get; set; } = new List<PurchaseOrderItem>();
    }

    public class PurchaseOrderItem
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PurchaseOrderId { get; set; }
        public Guid ProductId { get; set; }
        public int Quantity { get; set; }
        public decimal UnitCost { get; set; }
    }
}
