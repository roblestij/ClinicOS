using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OS.Domain.Entities;
using OS.Application.Interfaces;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Services
{
    public class FinancialService : IFinancialService
    {
        private readonly ClinicDbContext _dbContext;
        private readonly IAuditService _auditService;

        public FinancialService(ClinicDbContext dbContext, IAuditService auditService)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
            _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
        }

        public async Task<PaymentRecord> CreatePaymentRecordAsync(PaymentRecord record, Guid userId)
        {
            var lastRecord = await _dbContext.PaymentRecords
                .OrderBy(p => p.PaymentDate)
                .LastOrDefaultAsync();

            string prevHash = lastRecord?.TransactionHash ?? "GENESIS";
            record.TransactionHash = ComputeHash(record, prevHash);
            record.PaymentDate = DateTime.UtcNow;
            
            _dbContext.PaymentRecords.Add(record);
            await _dbContext.SaveChangesAsync();
            
            await _auditService.LogAsync(
                "CREATE",
                nameof(PaymentRecord),
                record.Id.ToString(),
                null,
                $"Folio: {record.Folio}, Amount: {record.Amount}, PaymentMethod: {record.PaymentMethod}, CreatedBy: {userId}");
            
            return record;
        }

        public async Task<FinancialIntegrityResult> VerifyFinancialIntegrityAsync()
        {
            var records = await _dbContext.PaymentRecords
                .OrderBy(p => p.PaymentDate)
                .ToListAsync();

            string prevHash = "GENESIS";
            foreach (var record in records)
            {
                string expectedHash = ComputeHash(record, prevHash);
                if (record.TransactionHash != expectedHash)
                {
                    return new FinancialIntegrityResult { IsIntegrityValid = false, Message = "Integrity compromised" };
                }
                prevHash = record.TransactionHash;
            }

            return new FinancialIntegrityResult { IsIntegrityValid = true };
        }

        public async Task VoidPaymentRecordAsync(Guid paymentId, Guid userId, string reason)
        {
            var record = await _dbContext.PaymentRecords.FindAsync(paymentId);
            if (record != null)
            {
                record.IsVoided = true;
                record.VoidReason = reason;
                record.VoidAt = DateTime.UtcNow;
                record.VoidBy = userId;
                
                var previous = await _dbContext.PaymentRecords
                    .Where(p => p.PaymentDate < record.PaymentDate)
                    .OrderByDescending(p => p.PaymentDate)
                    .FirstOrDefaultAsync();
                
                record.TransactionHash = ComputeHash(record, previous?.TransactionHash ?? "GENESIS");
                
                var subsequent = await _dbContext.PaymentRecords
                    .Where(p => p.PaymentDate > record.PaymentDate)
                    .OrderBy(p => p.PaymentDate)
                    .ToListAsync();
                
                string prevHash = record.TransactionHash;
                foreach (var sub in subsequent)
                {
                    sub.TransactionHash = ComputeHash(sub, prevHash);
                    prevHash = sub.TransactionHash;
                }

                await _dbContext.SaveChangesAsync();
                
                await _auditService.LogAsync(
                    "VOID",
                    nameof(PaymentRecord),
                    paymentId.ToString(),
                    null,
                    $"Voided by {userId}. Reason: {reason}");
            }
        }

        private string ComputeHash(PaymentRecord record, string prevHash)
        {
            using var sha256 = SHA256.Create();
            string data = $"{record.Id}|{record.Folio}|{record.Amount}|{record.PaymentMethod}|{record.ConceptId}|{record.PatientId}|{record.IsVoided}|{prevHash}";
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(data));
            return Convert.ToBase64String(bytes);
        }
    }
}
