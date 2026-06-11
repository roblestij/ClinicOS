using OS.Domain.Entities;

namespace OS.Application.Interfaces;

public interface IOrganizationSettingsService
{
    Task<OrganizationSettings?> GetSettingsAsync();
    Task<OrganizationSettings> CreateOrUpdateAsync(OrganizationSettings settings, Guid performedBy);
    Task<string> GetOrganizationNameAsync();
    Task<string> GetDefaultLanguageAsync();
    Task<string> GetTimeZoneAsync();
}
