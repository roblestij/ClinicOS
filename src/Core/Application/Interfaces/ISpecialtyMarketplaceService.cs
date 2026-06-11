using OS.Domain.Entities;

namespace OS.Application.Interfaces;

public interface ISpecialtyMarketplaceService
{
    Task<string> ExportPackageAsync(Guid specialtyProfileId);
    Task<SpecialtyPackage> ImportPackageAsync(string packageJson);
    Task<bool> ValidatePackageAsync(SpecialtyPackage package);
    Task<bool> InstallPackageAsync(SpecialtyPackage package);
    Task<bool> UninstallPackageAsync(string specialtyCode);
    Task<bool> UpgradePackageAsync(string specialtyCode, string newPackageJson);
    Task<List<SpecialtyPackage>> GetInstalledPackagesAsync();
    Task<List<SpecialtyPackage>> GetAvailablePackagesAsync();
}
