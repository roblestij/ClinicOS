using Microsoft.EntityFrameworkCore;
using OS.Domain.Entities;
using OS.Infrastructure.Data;
using OS.Application.Interfaces;

namespace OS.Infrastructure.Services;

public class RecoveryValidationService : IRecoveryValidationService
{
    private readonly ClinicDbContext _dbContext;

    public RecoveryValidationService(ClinicDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<RecoveryValidationResult> ValidateSystemIntegrityAsync()
    {
        var result = new RecoveryValidationResult();

        // Validate database connectivity
        try
        {
            await _dbContext.Database.CanConnectAsync();
            result.Details["DatabaseConnection"] = "Connected";
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Database connection failed: {ex.Message}");
            result.IsValid = false;
            return result;
        }

        // Validate critical tables exist and have data
        await ValidateCriticalTablesAsync(result);

        // Validate license
        await ValidateLicenseAsync(result);

        // Validate HWID bindings
        await ValidateHwidBindingsAsync(result);

        // Validate clinical data integrity
        await ValidateClinicalDataIntegrityAsync(result);

        result.IsValid = result.Errors.Count == 0;
        return result;
    }

    private async Task ValidateCriticalTablesAsync(RecoveryValidationResult result)
    {
        var criticalTables = new Dictionary<string, Func<Task<int>>>
        {
            ["Patients"] = () => _dbContext.Patients.CountAsync(),
            ["Users"] = () => _dbContext.Users.CountAsync(),
            ["ClinicalEncounters"] = () => _dbContext.ClinicalEncounters.CountAsync(),
            ["AdminRegistrations"] = () => _dbContext.AdminRegistrations.CountAsync()
        };

        foreach (var (tableName, countFunc) in criticalTables)
        {
            try
            {
                var count = await countFunc();
                result.Details[$"{tableName}Count"] = count;

                if (count == 0)
                {
                    result.Warnings.Add($"Critical table {tableName} is empty");
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Failed to validate table {tableName}: {ex.Message}");
            }
        }
    }

    private async Task ValidateLicenseAsync(RecoveryValidationResult result)
    {
        try
        {
            var adminReg = await _dbContext.AdminRegistrations.FirstOrDefaultAsync();
            if (adminReg == null)
            {
                result.Warnings.Add("No admin registration found");
                return;
            }

            result.Details["LicenseActive"] = adminReg.IsActive;
            result.Details["LicenseLevel"] = adminReg.MembershipLevel.ToString();

            if (!adminReg.IsActive)
            {
                result.Warnings.Add("License is not active");
            }

            if (adminReg.PlanEndDate.HasValue && adminReg.PlanEndDate.Value < DateTime.UtcNow)
            {
                result.Errors.Add("License has expired");
            }
        }
        catch (Exception ex)
        {
            result.Errors.Add($"License validation failed: {ex.Message}");
        }
    }

    private async Task ValidateHwidBindingsAsync(RecoveryValidationResult result)
    {
        try
        {
            var bindings = await _dbContext.HardwareBindings.CountAsync();
            result.Details["HwidBindings"] = bindings;

            if (bindings == 0)
            {
                result.Warnings.Add("No HWID bindings found");
            }
        }
        catch (Exception ex)
        {
            result.Errors.Add($"HWID validation failed: {ex.Message}");
        }
    }

    private async Task ValidateClinicalDataIntegrityAsync(RecoveryValidationResult result)
    {
        try
        {
            // Validate audit log integrity
            var auditLogs = await _dbContext.AuditLogs.CountAsync();
            result.Details["AuditLogs"] = auditLogs;

            // Validate immutable audit log
            var immutableLogs = await _dbContext.ImmutableAuditLogs.CountAsync();
            result.Details["ImmutableAuditLogs"] = immutableLogs;

            // Validate consent records
            var consents = await _dbContext.ConsentRecords.CountAsync();
            result.Details["ConsentRecords"] = consents;

            if (auditLogs == 0)
            {
                result.Warnings.Add("No audit logs found");
            }
        }
        catch (Exception ex)
        {
            result.Errors.Add($"Clinical data integrity validation failed: {ex.Message}");
        }
    }
}
