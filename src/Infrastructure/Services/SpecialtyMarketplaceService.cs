using OS.Application.Interfaces;
using OS.Domain.Entities;
using System.Text.Json;

namespace OS.Infrastructure.Services;

public class SpecialtyMarketplaceService : ISpecialtyMarketplaceService
{
    private readonly IRepository<SpecialtyProfile> _specialtyProfileRepository;
    private readonly IRepository<SpecialtyPackage> _specialtyPackageRepository;
    private readonly IUnitOfWork _unitOfWork;

    public SpecialtyMarketplaceService(
        IRepository<SpecialtyProfile> specialtyProfileRepository,
        IRepository<SpecialtyPackage> specialtyPackageRepository,
        IUnitOfWork unitOfWork)
    {
        _specialtyProfileRepository = specialtyProfileRepository;
        _specialtyPackageRepository = specialtyPackageRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<string> ExportPackageAsync(Guid specialtyProfileId)
    {
        var profile = await _specialtyProfileRepository.GetByIdAsync(specialtyProfileId);
        if (profile == null)
            throw new InvalidOperationException("Specialty profile not found");

        var package = new SpecialtyPackage
        {
            Name = profile.Name,
            Version = "1.0.0",
            SpecialtyCode = profile.Code,
            Description = $"Specialty package for {profile.Name}",
            RuntimeDefinitionJson = JsonSerializer.Serialize(new
            {
                profile.Theme,
                profile.EnabledWidgets,
                profile.RequiredFields,
                profile.OptionalFields,
                profile.FieldDefinitions,
                profile.LayoutDefinition
            }),
            ClinicalTemplatesJson = profile.TemplateBindings,
            ValidationRulesJson = profile.ValidationRules,
            CdsRulesJson = profile.ClinicalRuleBindings,
            IsCertified = true,
            CreatedAt = DateTime.UtcNow
        };

        return JsonSerializer.Serialize(package);
    }

    public Task<SpecialtyPackage> ImportPackageAsync(string packageJson)
    {
        try
        {
            var package = JsonSerializer.Deserialize<SpecialtyPackage>(packageJson);
            if (package == null)
                throw new InvalidOperationException("Invalid package format");

            return Task.FromResult(package);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to import package: {ex.Message}");
        }
    }

    public Task<bool> ValidatePackageAsync(SpecialtyPackage package)
    {
        if (string.IsNullOrWhiteSpace(package.Name))
            return Task.FromResult(false);

        if (string.IsNullOrWhiteSpace(package.SpecialtyCode))
            return Task.FromResult(false);

        if (string.IsNullOrWhiteSpace(package.Version))
            return Task.FromResult(false);

        if (string.IsNullOrWhiteSpace(package.RuntimeDefinitionJson))
            return Task.FromResult(false);

        try
        {
            // Structural validation - parse JSON
            var runtimeDoc = JsonDocument.Parse(package.RuntimeDefinitionJson);
            var templatesDoc = JsonDocument.Parse(package.ClinicalTemplatesJson);
            var validationDoc = JsonDocument.Parse(package.ValidationRulesJson);
            var cdsDoc = JsonDocument.Parse(package.CdsRulesJson);

            // Semantic validation - check required fields in RuntimeDefinition
            if (!runtimeDoc.RootElement.TryGetProperty("theme", out _) &&
                !runtimeDoc.RootElement.TryGetProperty("Theme", out _))
            {
                return Task.FromResult(false);
            }

            if (!runtimeDoc.RootElement.TryGetProperty("enabledWidgets", out _) &&
                !runtimeDoc.RootElement.TryGetProperty("EnabledWidgets", out _))
            {
                return Task.FromResult(false);
            }

            // Semantic validation - check ClinicalTemplates structure
            if (templatesDoc.RootElement.ValueKind != JsonValueKind.Object &&
                templatesDoc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return Task.FromResult(false);
            }

            // Semantic validation - check ValidationRules structure
            if (validationDoc.RootElement.ValueKind != JsonValueKind.Object &&
                validationDoc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return Task.FromResult(false);
            }

            // Semantic validation - check CdsRules structure
            if (cdsDoc.RootElement.ValueKind != JsonValueKind.Object &&
                cdsDoc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return Task.FromResult(false);
            }

            // Version compatibility check
            if (!IsValidVersionFormat(package.Version))
            {
                return Task.FromResult(false);
            }
        }
        catch
        {
            return Task.FromResult(false);
        }

        return Task.FromResult(true);
    }

    private bool IsValidVersionFormat(string version)
    {
        // Simple semantic version validation (major.minor.patch)
        var parts = version.Split('.');
        if (parts.Length != 3)
            return false;

        return parts.All(p => int.TryParse(p, out _));
    }

    public async Task<bool> InstallPackageAsync(SpecialtyPackage package)
    {
        if (!await ValidatePackageAsync(package))
            return false;

        var existingProfiles = await _specialtyProfileRepository
            .FindAsync(sp => sp.Code == package.SpecialtyCode);
        var existingProfile = existingProfiles.FirstOrDefault();

        if (existingProfile != null)
            return false;

        var profile = new SpecialtyProfile
        {
            Code = package.SpecialtyCode,
            Name = package.Name,
            Theme = "Default",
            TemplateBindings = package.ClinicalTemplatesJson,
            ValidationRules = package.ValidationRulesJson,
            ClinicalRuleBindings = package.CdsRulesJson
        };

        await _specialtyProfileRepository.AddAsync(profile);
        package.CreatedAt = DateTime.UtcNow;
        await _specialtyPackageRepository.AddAsync(package);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    public async Task<bool> UninstallPackageAsync(string specialtyCode)
    {
        var profiles = await _specialtyProfileRepository
            .FindAsync(sp => sp.Code == specialtyCode);
        var profile = profiles.FirstOrDefault();

        if (profile == null)
            return false;

        await _specialtyProfileRepository.DeleteAsync(profile);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    public async Task<bool> UpgradePackageAsync(string specialtyCode, string newPackageJson)
    {
        var package = await ImportPackageAsync(newPackageJson);
        if (!await ValidatePackageAsync(package))
            return false;

        var profiles = await _specialtyProfileRepository
            .FindAsync(sp => sp.Code == specialtyCode);
        var profile = profiles.FirstOrDefault();

        if (profile == null)
            return false;

        profile.Name = package.Name;
        profile.TemplateBindings = package.ClinicalTemplatesJson;
        profile.ValidationRules = package.ValidationRulesJson;
        profile.ClinicalRuleBindings = package.CdsRulesJson;

        await _specialtyProfileRepository.UpdateAsync(profile);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    public async Task<List<SpecialtyPackage>> GetInstalledPackagesAsync()
    {
        return (await _specialtyPackageRepository.GetAllAsync()).ToList();
    }

    public async Task<List<SpecialtyPackage>> GetAvailablePackagesAsync()
    {
        return (await _specialtyPackageRepository.GetAllAsync()).ToList();
    }
}
