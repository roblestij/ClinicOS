using System.Security.Cryptography;
using System.Text;
using OS.Application.Interfaces;
using OS.Domain.Entities;

namespace OS.Application.Services;

/// <summary>
/// Implementación del servicio de aceptación de avisos de privacidad para HIPAA y LFPDPPP.
/// Provee trazabilidad documental con firma digital SHA-256 del registro.
/// </summary>
public sealed class PrivacyNoticeAcceptanceService : IPrivacyNoticeAcceptanceService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditService _auditService;

    public PrivacyNoticeAcceptanceService(IUnitOfWork unitOfWork, IAuditService auditService)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
    }

    public async Task<PrivacyNoticeAcceptance> RecordAcceptanceAsync(
        string userId,
        string noticeVersion,
        PrivacyNoticeType noticeType,
        string complianceRegion,
        string language,
        AcceptanceMethod acceptanceMethod,
        string? ipAddress = null,
        string? userAgent = null,
        string? noticeContentHash = null,
        string? contextData = null)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException("El userId no puede estar vacio.", nameof(userId));
        if (string.IsNullOrWhiteSpace(noticeVersion))
            throw new ArgumentException("La version del aviso no puede estar vacia.", nameof(noticeVersion));

        var acceptance = new PrivacyNoticeAcceptance
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            NoticeVersion = noticeVersion,
            NoticeType = noticeType,
            ComplianceRegion = complianceRegion,
            Language = language,
            AcceptanceMethod = acceptanceMethod,
            AcceptedAtUtc = DateTime.UtcNow,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            NoticeContentHash = noticeContentHash,
            ContextData = contextData,
            IsActive = true,
            IsRevocable = true
        };

        // Firma digital SHA-256 del registro para integridad
        acceptance.DigitalSignature = ComputeDigitalSignature(acceptance);

        await _unitOfWork.Repository<PrivacyNoticeAcceptance>().AddAsync(acceptance);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(
            "PRIVACY_NOTICE_ACCEPTED",
            nameof(PrivacyNoticeAcceptance),
            acceptance.Id.ToString(),
            null,
            $"user={userId}|type={noticeType}|version={noticeVersion}|region={complianceRegion}|method={acceptanceMethod}");

        return acceptance;
    }

    public async Task<PrivacyNoticeAcceptance> RevokeAcceptanceAsync(Guid acceptanceId, string revocationReason)
    {
        if (string.IsNullOrWhiteSpace(revocationReason))
            throw new ArgumentException("El motivo de revocacion es obligatorio.", nameof(revocationReason));

        var acceptance = await _unitOfWork.Repository<PrivacyNoticeAcceptance>().GetByIdAsync(acceptanceId)
            ?? throw new InvalidOperationException($"PrivacyNoticeAcceptance no encontrada: {acceptanceId}");

        if (!acceptance.IsRevocable)
            throw new InvalidOperationException("Esta aceptacion no puede ser revocada.");

        if (acceptance.RevokedAtUtc.HasValue)
            return acceptance; // Ya estaba revocada

        acceptance.RevokedAtUtc = DateTime.UtcNow;
        acceptance.RevocationReason = revocationReason;
        acceptance.IsActive = false;

        await _unitOfWork.Repository<PrivacyNoticeAcceptance>().UpdateAsync(acceptance);
        await _unitOfWork.SaveChangesAsync();

        await _auditService.LogAsync(
            "PRIVACY_NOTICE_REVOKED",
            nameof(PrivacyNoticeAcceptance),
            acceptance.Id.ToString(),
            null,
            $"reason={revocationReason}");

        return acceptance;
    }

    public async Task<bool> HasAcceptedCurrentVersionAsync(string userId, PrivacyNoticeType noticeType, string currentVersion)
    {
        if (string.IsNullOrWhiteSpace(userId)) return false;

        var matches = await _unitOfWork.Repository<PrivacyNoticeAcceptance>()
            .FindAsync(a => a.UserId == userId
                         && a.NoticeType == noticeType
                         && a.NoticeVersion == currentVersion
                         && a.IsActive
                         && a.RevokedAtUtc == null);

        return matches.Any();
    }

    public async Task<IEnumerable<PrivacyNoticeAcceptance>> GetUserAcceptanceHistoryAsync(string userId)
    {
        var all = await _unitOfWork.Repository<PrivacyNoticeAcceptance>()
            .FindAsync(a => a.UserId == userId);
        return all.OrderByDescending(a => a.AcceptedAtUtc).ToList();
    }

    public async Task<PrivacyNoticeAcceptance?> GetCurrentAcceptanceAsync(string userId, PrivacyNoticeType noticeType)
    {
        var matches = await _unitOfWork.Repository<PrivacyNoticeAcceptance>()
            .FindAsync(a => a.UserId == userId
                         && a.NoticeType == noticeType
                         && a.IsActive
                         && a.RevokedAtUtc == null);

        return matches.OrderByDescending(a => a.AcceptedAtUtc).FirstOrDefault();
    }

    public async Task<IEnumerable<PrivacyNoticeAcceptance>> GetOutdatedAcceptancesAsync(string currentVersion)
    {
        var outdated = await _unitOfWork.Repository<PrivacyNoticeAcceptance>()
            .FindAsync(a => a.IsActive
                         && a.RevokedAtUtc == null
                         && a.NoticeVersion != currentVersion);

        return outdated.ToList();
    }

    /// <summary>
    /// Calcula firma digital SHA-256 del registro de aceptacion para detectar manipulacion.
    /// </summary>
    private static string ComputeDigitalSignature(PrivacyNoticeAcceptance acceptance)
    {
        var data = new StringBuilder();
        data.Append(acceptance.Id).Append('|');
        data.Append(acceptance.UserId).Append('|');
        data.Append(acceptance.NoticeVersion).Append('|');
        data.Append(acceptance.NoticeType).Append('|');
        data.Append(acceptance.ComplianceRegion).Append('|');
        data.Append(acceptance.Language).Append('|');
        data.Append(acceptance.AcceptedAtUtc.ToUniversalTime().Ticks).Append('|');
        data.Append(acceptance.AcceptanceMethod).Append('|');
        data.Append(acceptance.NoticeContentHash ?? "NULL");

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(data.ToString())));
    }
}
