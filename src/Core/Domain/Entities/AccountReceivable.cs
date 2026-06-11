using System;
using OS.Domain.Enums;

namespace OS.Domain.Entities
{
    public class AccountReceivable
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PatientId { get; set; }
        public Guid InvoiceId { get; set; }
        public decimal Amount { get; set; }
        public DateTime DueDate { get; set; }
        public AccountReceivableStatus Status { get; set; } = AccountReceivableStatus.Pending;
    }
}
