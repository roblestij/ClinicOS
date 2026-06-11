using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Interfaces;
using OS.Infrastructure.Data;
using OS.Infrastructure.Security;

namespace OS.Infrastructure.Services;

/// <summary>
/// Servicio para aprobación y gestión de licencias por parte del administrador.
/// El admin NO genera licencias, solo aprueba equipos. La licencia del admin tiene fecha de vencimiento.
/// </summary>
public class LicenseApprovalService : ILicenseApprovalService
{
    private readonly ClinicDbContext _dbContext;
    private readonly LicenseService _licenseService;
    private readonly IHardwareIdentifier _hardwareIdentifier;
    private readonly ISecureCredentialService _secureCredentialService;

    public LicenseApprovalService(
        ClinicDbContext dbContext,
        LicenseService licenseService,
        IHardwareIdentifier hardwareIdentifier,
        ISecureCredentialService secureCredentialService)
    {
        _dbContext = dbContext;
        _licenseService = licenseService;
        _hardwareIdentifier = hardwareIdentifier;
        _secureCredentialService = secureCredentialService;
    }

    public async Task<List<LicenseRequest>> GetPendingRequestsAsync(Guid adminRegistrationId)
    {
        return await _dbContext.LicenseRequests
            .AsNoTracking()
            .Where(r => r.AdminRegistrationId == adminRegistrationId && r.Status == LicenseRequestStatus.Pending)
            .OrderBy(r => r.RequestedAt)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    public async Task<LicenseDistribution?> ApproveRequestAsync(Guid requestId, Guid processedBy, string? reason = null)
    {
        var request = await _dbContext.LicenseRequests
            .Include(r => r.AdminRegistration)
            .FirstOrDefaultAsync(r => r.Id == requestId)
            .ConfigureAwait(false);

        if (request == null)
            return null;

        if (request.Status != LicenseRequestStatus.Pending)
            return null;

        // Verificar si el administrador puede aprobar más equipos
        var canApprove = await CanApproveMoreLicensesAsync(request.AdminRegistrationId).ConfigureAwait(false);
        if (!canApprove)
            return null;

        // Verificar si el HWID ya está aprobado para este administrador
        var existingDistribution = await _dbContext.LicenseDistributions
            .AsNoTracking()
            .AnyAsync(d => d.AdminRegistrationId == request.AdminRegistrationId && 
                          d.HwidHash == request.HwidHash && 
                          d.IsActive)
            .ConfigureAwait(false);

        if (existingDistribution)
            return null;

        // Obtener la licencia actual del administrador (no generar nueva)
        var adminLicenseKey = await GetAdminCurrentLicenseKeyAsync(request.AdminRegistrationId).ConfigureAwait(false);
        if (adminLicenseKey == null)
            return null;

        // Actualizar solicitud
        request.Status = LicenseRequestStatus.Approved;
        request.ProcessedAt = DateTime.UtcNow;
        request.ProcessedBy = processedBy;
        request.Reason = reason;

        // Crear distribución del equipo (solo aprobación, no generación de licencia)
        var distribution = new LicenseDistribution
        {
            Id = Guid.NewGuid(),
            AdminRegistrationId = request.AdminRegistrationId,
            HwidHash = request.HwidHash,
            LicenseKeyContent = adminLicenseKey, // Usar la licencia del admin
            LicenseKeyFileName = "ClinicOS.key",
            RequestId = request.Id,
            DistributedAt = DateTime.UtcNow,
            DistributionMethod = request.Source == LicenseRequestSource.LocalNetwork ? "LAN" : "Manual",
            Notes = reason,
            IsActive = true
        };

        _dbContext.LicenseDistributions.Add(distribution);
        await _dbContext.SaveChangesAsync().ConfigureAwait(false);

        return distribution;
    }

    public async Task<bool> DenyRequestAsync(Guid requestId, Guid processedBy, string? reason = null)
    {
        var request = await _dbContext.LicenseRequests
            .FirstOrDefaultAsync(r => r.Id == requestId)
            .ConfigureAwait(false);

        if (request == null || request.Status != LicenseRequestStatus.Pending)
            return false;

        request.Status = LicenseRequestStatus.Denied;
        request.ProcessedAt = DateTime.UtcNow;
        request.ProcessedBy = processedBy;
        request.Reason = reason;

        await _dbContext.SaveChangesAsync().ConfigureAwait(false);
        return true;
    }

    public async Task<bool> RevokeLicenseAsync(Guid distributionId, Guid processedBy, string reason)
    {
        var distribution = await _dbContext.LicenseDistributions
            .FirstOrDefaultAsync(d => d.Id == distributionId)
            .ConfigureAwait(false);

        if (distribution == null || !distribution.IsActive)
            return false;

        distribution.IsActive = false;
        distribution.RevokedAt = DateTime.UtcNow;
        distribution.RevocationReason = reason;

        await _dbContext.SaveChangesAsync().ConfigureAwait(false);
        return true;
    }

    public async Task<List<LicenseDistribution>> GetDistributedLicensesAsync(Guid adminRegistrationId)
    {
        return await _dbContext.LicenseDistributions
            .AsNoTracking()
            .Include(d => d.AdminRegistration)
            .Where(d => d.AdminRegistrationId == adminRegistrationId)
            .OrderByDescending(d => d.DistributedAt)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    public async Task<bool> CanApproveMoreLicensesAsync(Guid adminRegistrationId)
    {
        var adminRegistration = await _dbContext.AdminRegistrations
            .AsNoTracking()
            .FirstOrDefaultAsync(ar => ar.Id == adminRegistrationId)
            .ConfigureAwait(false);

        if (adminRegistration == null || !adminRegistration.IsActive)
            return false;

        var activeCount = await GetActiveLicenseCountAsync(adminRegistrationId).ConfigureAwait(false);
        return activeCount < adminRegistration.MaxHwidLimit;
    }

    public async Task<int> GetActiveLicenseCountAsync(Guid adminRegistrationId)
    {
        return await _dbContext.LicenseDistributions
            .AsNoTracking()
            .CountAsync(d => d.AdminRegistrationId == adminRegistrationId && d.IsActive)
            .ConfigureAwait(false);
    }

    public async Task<bool> RenewAdminLicenseAsync(Guid adminRegistrationId, DateTime newPlanEndDate)
    {
        try
        {
            var adminRegistration = await _dbContext.AdminRegistrations
                .FirstOrDefaultAsync(ar => ar.Id == adminRegistrationId)
                .ConfigureAwait(false);

            if (adminRegistration == null)
                return false;

            adminRegistration.PlanEndDate = CalculateAccumulatedPlanEndDate(adminRegistration.PlanEndDate, newPlanEndDate);
            adminRegistration.UpdatedAt = DateTime.UtcNow;

            // Generar nueva licencia para el admin
            var newLicenseKey = await GenerateNewAdminLicenseAsync(adminRegistration).ConfigureAwait(false);
            if (newLicenseKey == null)
                return false;

            // Guardar nueva licencia en el archivo
            var licenseDirectory = _licenseService.GetLicenseDirectory();
            Directory.CreateDirectory(licenseDirectory);
            var licenseFilePath = Path.Combine(licenseDirectory, "ClinicOS.key");
            await File.WriteAllTextAsync(licenseFilePath, newLicenseKey).ConfigureAwait(false);

            // Actualizar todas las distribuciones activas con la nueva licencia
            var activeDistributions = await _dbContext.LicenseDistributions
                .Where(d => d.AdminRegistrationId == adminRegistrationId && d.IsActive)
                .ToListAsync()
                .ConfigureAwait(false);

            foreach (var distribution in activeDistributions)
            {
                distribution.LicenseKeyContent = newLicenseKey;
                distribution.Notes = $"Renovada el {DateTime.UtcNow:yyyy-MM-dd}";
            }

            await _dbContext.SaveChangesAsync().ConfigureAwait(false);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> IsLicenseExpiringSoonAsync(Guid adminRegistrationId)
    {
        var adminRegistration = await _dbContext.AdminRegistrations
            .AsNoTracking()
            .FirstOrDefaultAsync(ar => ar.Id == adminRegistrationId)
            .ConfigureAwait(false);

        if (adminRegistration == null || !adminRegistration.PlanEndDate.HasValue)
            return false;

        var daysUntilExpiration = (adminRegistration.PlanEndDate.Value - DateTime.UtcNow).Days;
        return daysUntilExpiration <= 7 && daysUntilExpiration >= 0;
    }

    private async Task<string?> GetAdminCurrentLicenseKeyAsync(Guid adminRegistrationId)
    {
        try
        {
            // Leer el archivo de licencia del administrador desde el directorio de licencias
            var licenseDirectory = _licenseService.GetLicenseDirectory();
            var licenseFilePath = Path.Combine(licenseDirectory, "ClinicOS.key");

            if (!File.Exists(licenseFilePath))
                return null;

            return await File.ReadAllTextAsync(licenseFilePath).ConfigureAwait(false);
        }
        catch
        {
            return null;
        }
    }

    private async Task<string?> GenerateNewAdminLicenseAsync(AdminRegistration adminRegistration)
    {
        try
        {
            // Determinar tipo de licencia según el plan
            var licenseType = adminRegistration.PlanEndDate.HasValue
                ? (adminRegistration.PlanEndDate.Value - adminRegistration.PlanStartDate).TotalDays > 365
                    ? Domain.Enums.LicenseType.Annual
                    : Domain.Enums.LicenseType.Monthly
                : Domain.Enums.LicenseType.Lifetime;

            // Determinar edición según nivel de membresía
            var edition = adminRegistration.MembershipLevel switch
            {
                MembershipLevel.Level1 => Domain.Enums.LicenseEdition.FullStandard,
                MembershipLevel.Level2 => Domain.Enums.LicenseEdition.FullSubAdministrator,
                MembershipLevel.Level3 => Domain.Enums.LicenseEdition.FullAdministrator,
                MembershipLevel.Level4 => Domain.Enums.LicenseEdition.FullUnlimited,
                _ => Domain.Enums.LicenseEdition.FullStandard
            };

            // Generar PIN temporal (6 dígitos numéricos)
            var pin = new Random().Next(100000, 999999).ToString();

            // Obtener HWID del admin (para licencia no bound a máquina específica)
            var hwid = await _hardwareIdentifier.GetHardwareIdAsync().ConfigureAwait(false);
            var hwidHash = hwid.ToString();

            var pfxPath = Environment.GetEnvironmentVariable("SOFTWAREOS_LICENSE_SIGNING_PFX_PATH")
                ?? ClinicOsCertificatePaths.GetLicenseSigningPrivatePath();

            if (!File.Exists(pfxPath))
                return null;

            var pfxPassword = _secureCredentialService.GetCredential(LicenseSigningCredentialKeys.PfxPassword);
            if (string.IsNullOrWhiteSpace(pfxPassword))
                return null;

            var licenseKey = OS.Infrastructure.Security.LicenseKeyIssuer.CreateMachineBoundKey(
                pfxPath,
                pfxPassword,
                hwidHash,
                pin,
                licenseType,
                edition,
                Domain.Enums.LicenseMarket.Mexico,
                adminRegistration.PlanStartDate,
                adminRegistration.PlanStartDate,
                adminRegistration.PlanEndDate);

            return licenseKey;
        }
        catch
        {
            return null;
        }
    }

    private static DateTime? CalculateAccumulatedPlanEndDate(DateTime? currentPlanEndDate, DateTime renewalPlanEndDate)
    {
        if (renewalPlanEndDate == DateTime.MaxValue)
            return null;

        var renewalPeriod = InferRenewalPeriod(DateTime.UtcNow, renewalPlanEndDate);
        var anchor = currentPlanEndDate.HasValue && currentPlanEndDate.Value > DateTime.UtcNow
            ? currentPlanEndDate.Value
            : DateTime.UtcNow;

        return renewalPeriod switch
        {
            RenewalPeriod.Monthly => anchor.AddMonths(1),
            RenewalPeriod.Annual => anchor.AddYears(1),
            _ => renewalPlanEndDate > anchor ? renewalPlanEndDate : anchor
        };
    }

    private static RenewalPeriod InferRenewalPeriod(DateTime renewalDate, DateTime requestedEndDate)
    {
        var days = (requestedEndDate - renewalDate).TotalDays;
        if (days >= 350)
            return RenewalPeriod.Annual;
        if (days >= 25)
            return RenewalPeriod.Monthly;
        return RenewalPeriod.Custom;
    }

    private enum RenewalPeriod
    {
        Custom,
        Monthly,
        Annual
    }
}
