using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Enums;
using OS.Domain.Interfaces;
using AppAuditService = OS.Application.Interfaces.IAuditService;
using OS.Infrastructure.Data;
using Serilog;

namespace OS.Infrastructure.Security;

public interface ILicenseHardwareGuardService
{
    Task<bool> AuthorizeAdditionalDeviceAsync(Guid authorizedBy, string authorizationReason, CancellationToken cancellationToken = default);
    Task EnsureNoSilentHardwareSubstitutionAsync(string currentMachineHash, CancellationToken cancellationToken = default);
}

public sealed class LicenseHardwareGuardService : ILicenseHardwareGuardService
{
    private readonly LicenseDbContext _licenseDb;
    private readonly ILicenseService _licenseService;
    private readonly AppAuditService _audit;

    public LicenseHardwareGuardService(LicenseDbContext licenseDb, ILicenseService licenseService, AppAuditService audit)
    {
        _licenseDb = licenseDb;
        _licenseService = licenseService;
        _audit = audit;
    }

    public async Task EnsureNoSilentHardwareSubstitutionAsync(string currentMachineHash, CancellationToken cancellationToken = default)
    {
        var licenseHash = _licenseService.Current.MachineFingerprintHash;
        if (string.IsNullOrWhiteSpace(licenseHash))
            return;

        if (!string.Equals(licenseHash, currentMachineHash, StringComparison.Ordinal))
        {
            await _audit.LogWarningAsync(
                "LICENSE",
                "HWID_SUBSTITUTION_BLOCKED",
                "Intento de sustitución silenciosa de HWID detectado y bloqueado.",
                null,
                cancellationToken);
            throw new InvalidOperationException("Sustitución de HWID no autorizada.");
        }
    }

    public async Task<bool> AuthorizeAdditionalDeviceAsync(Guid authorizedBy, string authorizationReason, CancellationToken cancellationToken = default)
    {
        var license = _licenseService.Current;
        var registeredCount = await _licenseDb.HardwareBindings
            .Select(b => b.MachineFingerprintHash)
            .Distinct()
            .CountAsync(cancellationToken);

        if (registeredCount >= license.MaxHardwareIds)
        {
            await _audit.LogWarningAsync(
                "LICENSE",
                "HWID_LIMIT_DENIED",
                $"Límite de dispositivos alcanzado ({license.MaxHardwareIds}). Autorización explícita requerida: {authorizationReason}",
                authorizedBy,
                cancellationToken);
            return false;
        }

        await _audit.LogInfoAsync(
            "LICENSE",
            "HWID_AUTHORIZED",
            authorizationReason,
            authorizedBy,
            cancellationToken);

        return true;
    }
}
