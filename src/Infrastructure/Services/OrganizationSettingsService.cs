using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Services;

public class OrganizationSettingsService : IOrganizationSettingsService
{
    private readonly ClinicDbContext _dbContext;
    private readonly IAuditService _audit;

    public OrganizationSettingsService(ClinicDbContext dbContext, IAuditService audit)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    }

    public async Task<OrganizationSettings?> GetSettingsAsync()
    {
        return await _dbContext.OrganizationSettings.FirstOrDefaultAsync();
    }

    public async Task<OrganizationSettings> CreateOrUpdateAsync(OrganizationSettings settings, Guid performedBy)
    {
        var existing = await _dbContext.OrganizationSettings.FirstOrDefaultAsync();

        if (existing == null)
        {
            settings.CreatedAt = DateTime.UtcNow;
            settings.CreatedBy = performedBy;
            settings.UpdatedAt = DateTime.UtcNow;
            settings.UpdatedBy = performedBy;

            _dbContext.OrganizationSettings.Add(settings);
            await _dbContext.SaveChangesAsync();
            await _audit.LogInfoAsync("ORGANIZATION", "SETTINGS_CREATED", settings.Id.ToString(), performedBy);
            return settings;
        }
        else
        {
            existing.CommercialName = settings.CommercialName;
            existing.LegalName = settings.LegalName;
            existing.TaxId = settings.TaxId;
            existing.Address = settings.Address;
            existing.Phone = settings.Phone;
            existing.Email = settings.Email;
            existing.Logo = settings.Logo;
            existing.DefaultLanguage = settings.DefaultLanguage;
            existing.TimeZone = settings.TimeZone;
            existing.UpdatedAt = DateTime.UtcNow;
            existing.UpdatedBy = performedBy;

            await _dbContext.SaveChangesAsync();
            await _audit.LogInfoAsync("ORGANIZATION", "SETTINGS_UPDATED", existing.Id.ToString(), performedBy);
            return existing;
        }
    }

    public async Task<string> GetOrganizationNameAsync()
    {
        var settings = await GetSettingsAsync();
        return settings?.CommercialName ?? string.Empty;
    }

    public async Task<string> GetDefaultLanguageAsync()
    {
        var settings = await GetSettingsAsync();
        return settings?.DefaultLanguage ?? "es";
    }

    public async Task<string> GetTimeZoneAsync()
    {
        var settings = await GetSettingsAsync();
        return settings?.TimeZone ?? "America/Mexico_City";
    }
}
