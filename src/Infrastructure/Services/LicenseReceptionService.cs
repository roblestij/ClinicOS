using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Interfaces;
using OS.Infrastructure.Data;
using OS.Infrastructure.Security;

namespace OS.Infrastructure.Services;

/// <summary>
/// Servicio para recepción y solicitud de licencias desde el lado del cliente.
/// </summary>
public class LicenseReceptionService : ILicenseReceptionService
{
    private readonly ClinicDbContext _dbContext;
    private readonly IHardwareIdentifier _hardwareIdentifier;
    private readonly LicenseService _licenseService;

    public LicenseReceptionService(
        ClinicDbContext dbContext,
        IHardwareIdentifier hardwareIdentifier,
        LicenseService licenseService)
    {
        _dbContext = dbContext;
        _hardwareIdentifier = hardwareIdentifier;
        _licenseService = licenseService;
    }

    public async Task<LicenseRequest?> CreateLicenseRequestAsync(
        Guid adminRegistrationId,
        string hwidHash,
        string clinicName,
        string requesterName,
        string requesterEmail,
        string contactPhone,
        LicenseRequestSource source = LicenseRequestSource.LocalNetwork)
    {
        // Verificar si ya existe una solicitud pendiente para este HWID
        var existingRequest = await _dbContext.LicenseRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.AdminRegistrationId == adminRegistrationId && 
                                     r.HwidHash == hwidHash && 
                                     r.Status == LicenseRequestStatus.Pending)
            .ConfigureAwait(false);

        if (existingRequest != null)
            return existingRequest;

        // Verificar si ya existe una licencia activa para este HWID
        var existingLicense = await _dbContext.LicenseDistributions
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.AdminRegistrationId == adminRegistrationId && 
                                     d.HwidHash == hwidHash && 
                                     d.IsActive)
            .ConfigureAwait(false);

        if (existingLicense != null)
            return null;

        // Obtener nombre del equipo
        var computerName = Environment.MachineName;
        var networkAddress = source == LicenseRequestSource.LocalNetwork 
            ? GetLocalIPAddress() 
            : null;

        var request = new LicenseRequest
        {
            Id = Guid.NewGuid(),
            AdminRegistrationId = adminRegistrationId,
            HwidHash = hwidHash,
            Source = source,
            ComputerName = computerName,
            NetworkAddress = networkAddress,
            ClinicName = clinicName,
            ContactPhone = contactPhone,
            RequestedLicenses = 1,
            RequesterName = requesterName,
            RequesterEmail = requesterEmail,
            Status = LicenseRequestStatus.Pending,
            RequestedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7) // Expira en 7 días si no es procesada
        };

        _dbContext.LicenseRequests.Add(request);
        await _dbContext.SaveChangesAsync().ConfigureAwait(false);

        return request;
    }

    public async Task<LicenseRequest?> CheckPendingLicenseAsync(string hwidHash, Guid adminRegistrationId)
    {
        return await _dbContext.LicenseRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.AdminRegistrationId == adminRegistrationId && 
                                     r.HwidHash == hwidHash && 
                                     r.Status == LicenseRequestStatus.Approved)
            .ConfigureAwait(false);
    }

    public async Task<bool> ReceiveAndInstallLicenseAsync(Guid requestId, string licenseKeyContent)
    {
        try
        {
            var request = await _dbContext.LicenseRequests
                .FirstOrDefaultAsync(r => r.Id == requestId)
                .ConfigureAwait(false);

            if (request == null || request.Status != LicenseRequestStatus.Approved)
                return false;

            // Obtener el directorio de licencias
            var licenseDirectory = _licenseService.GetLicenseDirectory();
            Directory.CreateDirectory(licenseDirectory);

            // Guardar el archivo de licencia
            var licenseFilePath = Path.Combine(licenseDirectory, "ClinicOS.key");
            await File.WriteAllTextAsync(licenseFilePath, licenseKeyContent).ConfigureAwait(false);

            // Actualizar la solicitud
            request.Status = LicenseRequestStatus.Activated;
            request.ActivatedAt = DateTime.UtcNow;
            request.KeySentAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync().ConfigureAwait(false);

            // Recargar el servicio de licencias
            await _licenseService.ValidateCurrentMachineAsync(null).ConfigureAwait(false);

            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> SendRequestToAdminAsync(Guid requestId, string adminNetworkAddress)
    {
        try
        {
            var request = await _dbContext.LicenseRequests
                .FirstOrDefaultAsync(r => r.Id == requestId)
                .ConfigureAwait(false);

            if (request == null || request.IsSent)
                return false;

            // La comunicación LAN real se implementa en LicenseValidationService
            // Este método prepara la solicitud para ser enviada al servidor
            request.IsSent = true;
            request.SentAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync().ConfigureAwait(false);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<LicenseRequest?> GetRequestStatusAsync(Guid requestId)
    {
        return await _dbContext.LicenseRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == requestId)
            .ConfigureAwait(false);
    }

    public async Task<bool> CancelRequestAsync(Guid requestId)
    {
        var request = await _dbContext.LicenseRequests
            .FirstOrDefaultAsync(r => r.Id == requestId)
            .ConfigureAwait(false);

        if (request == null || request.Status != LicenseRequestStatus.Pending)
            return false;

        request.Status = LicenseRequestStatus.Excluded;
        await _dbContext.SaveChangesAsync().ConfigureAwait(false);
        return true;
    }

    private string? GetLocalIPAddress()
    {
        try
        {
            var host = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName());
            foreach (var ip in host.AddressList)
            {
                if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    return ip.ToString();
                }
            }
        }
        catch
        {
            // Ignorar errores
        }
        return null;
    }
}
