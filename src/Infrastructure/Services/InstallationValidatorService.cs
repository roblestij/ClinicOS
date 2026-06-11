using Microsoft.EntityFrameworkCore;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Services;

public sealed class InstallationValidationResult
{
    public bool IsValid { get; set; }
    public bool DatabaseAccessible { get; set; }
    public bool LicenseValid { get; set; }
    public bool HwidValid { get; set; }
    public bool MigrationsApplied { get; set; }
    public Dictionary<string, bool> RequiredFiles { get; set; } = new();
    public List<string> Errors { get; set; } = new();
}

public sealed class InstallationValidatorService
{
    private readonly ClinicDbContext _dbContext;

    public InstallationValidatorService(ClinicDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<InstallationValidationResult> ValidateAsync(IEnumerable<string>? requiredFiles = null, CancellationToken cancellationToken = default)
    {
        var result = new InstallationValidationResult();

        result.DatabaseAccessible = await ValidateDatabaseAsync(cancellationToken);
        result.LicenseValid = await ValidateLicenseAsync(cancellationToken);
        result.HwidValid = await ValidateHwidAsync(cancellationToken);
        result.MigrationsApplied = await ValidateMigrationsAsync(cancellationToken);
        result.RequiredFiles = ValidateRequiredFiles(requiredFiles);

        if (!result.DatabaseAccessible) result.Errors.Add("Database not accessible.");
        if (!result.LicenseValid) result.Errors.Add("License is not valid.");
        if (!result.HwidValid) result.Errors.Add("No valid HWID binding found.");
        if (!result.MigrationsApplied) result.Errors.Add("Pending migrations detected.");
        if (result.RequiredFiles.Any(kv => !kv.Value)) result.Errors.Add("Required files are missing.");

        result.IsValid = result.Errors.Count == 0;
        return result;
    }

    private async Task<bool> ValidateDatabaseAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _dbContext.Database.CanConnectAsync(cancellationToken);
        }
        catch
        {
            return false;
        }
    }

    private async Task<bool> ValidateLicenseAsync(CancellationToken cancellationToken)
    {
        var adminRegistration = await _dbContext.AdminRegistrations
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (adminRegistration is null || !adminRegistration.IsActive)
            return false;

        return !adminRegistration.PlanEndDate.HasValue || adminRegistration.PlanEndDate.Value >= DateTime.UtcNow;
    }

    private async Task<bool> ValidateHwidAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.HardwareBindings
            .AsNoTracking()
            .AnyAsync(cancellationToken);
    }

    private async Task<bool> ValidateMigrationsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var pending = await _dbContext.Database.GetPendingMigrationsAsync(cancellationToken);
            return !pending.Any();
        }
        catch (InvalidOperationException)
        {
            // InMemory provider does not support relational migrations.
            return true;
        }
    }

    private static Dictionary<string, bool> ValidateRequiredFiles(IEnumerable<string>? requiredFiles)
    {
        var status = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        if (requiredFiles is null)
            return status;

        foreach (var file in requiredFiles)
        {
            if (string.IsNullOrWhiteSpace(file))
                continue;

            status[file] = File.Exists(file);
        }

        return status;
    }
}
