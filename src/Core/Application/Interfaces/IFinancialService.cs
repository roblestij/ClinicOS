using OS.Domain.Entities;

namespace OS.Application.Interfaces;

public interface IFinancialService
{
    Task<PaymentRecord> CreatePaymentRecordAsync(PaymentRecord record, Guid userId);
    Task<FinancialIntegrityResult> VerifyFinancialIntegrityAsync();
    Task VoidPaymentRecordAsync(Guid paymentId, Guid userId, string reason);
}

public class FinancialIntegrityResult
{
    public bool IsIntegrityValid { get; set; }
    public string? Message { get; set; }
}
