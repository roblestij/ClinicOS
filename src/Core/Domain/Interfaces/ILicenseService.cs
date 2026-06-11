using OS.Domain.Entities;

namespace OS.Domain.Interfaces;

public interface ILicenseService
{
    LicenseInfo Current { get; }
    Task<LicenseInfo> ValidateCurrentMachineAsync(string? pin = null);
    Task<LicenseInfo> ImportLicenseKeyAsync(string keyFilePath, string pin);
    string GetLicenseDirectory();
    string GetMachineFingerprintHash();

    // FASE 3.1 — Renovaciones (current/pending license)
    Task ImportPendingLicenseAsync(string keyFilePath, string pin);
    bool HasPendingLicense();
    Task<LicenseInfo?> GetPendingLicenseInfoAsync(string pin);
    Task CheckAndActivatePendingLicenseAsync(string pin);
}
