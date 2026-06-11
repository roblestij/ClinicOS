using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Services;

/// <summary>
/// Implementación del servicio de auditoría inmutable con hash SHA-256.
/// </summary>
public class ImmutableAuditService : IImmutableAuditService
{
    private readonly ClinicDbContext _dbContext;
    private readonly ILogger<ImmutableAuditService> _logger;

    public ImmutableAuditService(ClinicDbContext dbContext, ILogger<ImmutableAuditService> logger)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Guid> LogEventAsync(ImmutableAuditLog auditLog)
    {
        if (auditLog == null)
            throw new ArgumentNullException(nameof(auditLog));

        // Obtener el hash del último registro para mantener la cadena
        var lastLog = await _dbContext.ImmutableAuditLogs
            .OrderByDescending(l => l.Timestamp)
            .FirstOrDefaultAsync();

        auditLog.PreviousHash = lastLog?.ContentHash;
        auditLog.ContentHash = auditLog.CalculateHash();
        auditLog.Timestamp = DateTime.UtcNow;

        _dbContext.ImmutableAuditLogs.Add(auditLog);
        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Audit event logged: {ActionType} by {UserId} at {Timestamp}", 
            auditLog.ActionType, auditLog.UserId, auditLog.Timestamp);

        return auditLog.Id;
    }

    public async Task<Guid> LogAccessAsync(AccessAuditRecord accessRecord)
    {
        if (accessRecord == null)
            throw new ArgumentNullException(nameof(accessRecord));

        // Crear registro de auditoría inmutable correspondiente
        var auditLog = new ImmutableAuditLog
        {
            ActionType = "Access",
            UserId = accessRecord.UserId,
            UserName = accessRecord.UserName,
            HwidHash = accessRecord.HwidHash,
            Module = accessRecord.Module,
            EntityType = accessRecord.EntityType,
            EntityId = accessRecord.EntityId,
            EventData = $"View: {accessRecord.ViewName}, AccessType: {accessRecord.AccessType}",
            IpAddress = accessRecord.IpAddress,
            Timestamp = DateTime.UtcNow
        };

        var auditLogId = await LogEventAsync(auditLog);
        accessRecord.ImmutableAuditLogId = auditLogId;

        _dbContext.AccessAuditRecords.Add(accessRecord);
        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Access logged: {Module} by {UserId}", accessRecord.Module, accessRecord.UserId);

        return accessRecord.Id;
    }

    public async Task<Guid> LogPrintAsync(PrintAuditRecord printRecord)
    {
        if (printRecord == null)
            throw new ArgumentNullException(nameof(printRecord));

        // Crear registro de auditoría inmutable correspondiente
        var auditLog = new ImmutableAuditLog
        {
            ActionType = "Print",
            UserId = printRecord.UserId,
            UserName = printRecord.UserName,
            HwidHash = printRecord.HwidHash,
            Module = printRecord.Module,
            EntityType = printRecord.EntityType,
            EntityId = printRecord.EntityId,
            EventData = $"Document: {printRecord.DocumentName}, Type: {printRecord.DocumentType}, Copies: {printRecord.Copies}",
            IpAddress = null,
            Timestamp = DateTime.UtcNow
        };

        var auditLogId = await LogEventAsync(auditLog);
        printRecord.ImmutableAuditLogId = auditLogId;

        _dbContext.PrintAuditRecords.Add(printRecord);
        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Print logged: {DocumentName} by {UserId}", printRecord.DocumentName, printRecord.UserId);

        return printRecord.Id;
    }

    public async Task EndAccessAsync(Guid accessRecordId)
    {
        var accessRecord = await _dbContext.AccessAuditRecords.FindAsync(accessRecordId);
        if (accessRecord == null)
            throw new ArgumentException($"Access record not found: {accessRecordId}");

        accessRecord.AccessEndTime = DateTime.UtcNow;
        accessRecord.DurationSeconds = (int)(accessRecord.AccessEndTime.Value - accessRecord.AccessStartTime).TotalSeconds;

        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Access ended: {AccessRecordId}, Duration: {Duration}s", 
            accessRecordId, accessRecord.DurationSeconds);
    }

    public async Task<IEnumerable<ImmutableAuditLog>> GetAuditHistoryByUserAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null)
    {
        var query = _dbContext.ImmutableAuditLogs.Where(l => l.UserId == userId);

        if (startDate.HasValue)
            query = query.Where(l => l.Timestamp >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(l => l.Timestamp <= endDate.Value);

        return await query.OrderByDescending(l => l.Timestamp).ToListAsync();
    }

    public async Task<IEnumerable<ImmutableAuditLog>> GetAuditHistoryByEntityAsync(Guid entityId, string entityType)
    {
        return await _dbContext.ImmutableAuditLogs
            .Where(l => l.EntityId == entityId && l.EntityType == entityType)
            .OrderByDescending(l => l.Timestamp)
            .ToListAsync();
    }

    public async Task<IEnumerable<AccessAuditRecord>> GetAccessHistoryByUserAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null)
    {
        var query = _dbContext.AccessAuditRecords.Where(a => a.UserId == userId);

        if (startDate.HasValue)
            query = query.Where(a => a.AccessStartTime >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(a => a.AccessStartTime <= endDate.Value);

        return await query.OrderByDescending(a => a.AccessStartTime).ToListAsync();
    }

    public async Task<IEnumerable<PrintAuditRecord>> GetPrintHistoryByUserAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null)
    {
        var query = _dbContext.PrintAuditRecords.Where(p => p.UserId == userId);

        if (startDate.HasValue)
            query = query.Where(p => p.PrintTimestamp >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(p => p.PrintTimestamp <= endDate.Value);

        return await query.OrderByDescending(p => p.PrintTimestamp).ToListAsync();
    }

    public async Task<bool> VerifyAuditChainIntegrityAsync()
    {
        var logs = await _dbContext.ImmutableAuditLogs
            .OrderBy(l => l.Timestamp)
            .ToListAsync();

        string? previousHash = null;
        foreach (var log in logs)
        {
            if (previousHash != null && log.PreviousHash != previousHash)
            {
                _logger.LogError("Audit chain integrity broken at log {LogId}", log.Id);
                return false;
            }

            if (!log.VerifyIntegrity())
            {
                _logger.LogError("Audit log integrity verification failed at log {LogId}", log.Id);
                return false;
            }

            previousHash = log.ContentHash;
        }

        _logger.LogInformation("Audit chain integrity verified successfully");
        return true;
    }

    public async Task<IEnumerable<ImmutableAuditLog>> GetSuspiciousActivitiesAsync(DateTime? startDate = null, DateTime? endDate = null)
    {
        var query = _dbContext.ImmutableAuditLogs.Where(l => l.IsSuspicious);

        if (startDate.HasValue)
            query = query.Where(l => l.Timestamp >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(l => l.Timestamp <= endDate.Value);

        return await query.OrderByDescending(l => l.Timestamp).ToListAsync();
    }

    public async Task MarkAsSuspiciousAsync(Guid auditLogId, string reason)
    {
        var log = await _dbContext.ImmutableAuditLogs.FindAsync(auditLogId);
        if (log == null)
            throw new ArgumentException($"Audit log not found: {auditLogId}");

        log.IsSuspicious = true;
        log.SuspiciousReason = reason;

        await _dbContext.SaveChangesAsync();

        _logger.LogWarning("Audit log marked as suspicious: {LogId}, Reason: {Reason}", auditLogId, reason);
    }

    public async Task<string> GenerateComplianceReportAsync(DateTime startDate, DateTime endDate)
    {
        var logs = await _dbContext.ImmutableAuditLogs
            .Where(l => l.Timestamp >= startDate && l.Timestamp <= endDate)
            .OrderBy(l => l.Timestamp)
            .ToListAsync();

        var accesses = await _dbContext.AccessAuditRecords
            .Where(a => a.AccessStartTime >= startDate && a.AccessStartTime <= endDate)
            .OrderBy(a => a.AccessStartTime)
            .ToListAsync();

        var prints = await _dbContext.PrintAuditRecords
            .Where(p => p.PrintTimestamp >= startDate && p.PrintTimestamp <= endDate)
            .OrderBy(p => p.PrintTimestamp)
            .ToListAsync();

        var report = new System.Text.StringBuilder();
        report.AppendLine("=== REPORTE DE COMPLIANCE DE AUDITORÍA ===");
        report.AppendLine($"Periodo: {startDate:yyyy-MM-dd} a {endDate:yyyy-MM-dd}");
        report.AppendLine($"Fecha de generación: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        report.AppendLine();
        report.AppendLine("--- RESUMEN ---");
        report.AppendLine($"Total de eventos de auditoría: {logs.Count}");
        report.AppendLine($"Total de accesos: {accesses.Count}");
        report.AppendLine($"Total de impresiones: {prints.Count}");
        report.AppendLine($"Eventos sospechosos: {logs.Count(l => l.IsSuspicious)}");
        report.AppendLine();
        report.AppendLine("--- INTEGRIDAD DE LA CADENA ---");
        var integrityVerified = await VerifyAuditChainIntegrityAsync();
        report.AppendLine($"Integridad verificada: {(integrityVerified ? "SÍ" : "NO")}");
        report.AppendLine();
        report.AppendLine("--- EVENTOS POR MÓDULO ---");
        var eventsByModule = logs.GroupBy(l => l.Module);
        foreach (var group in eventsByModule)
        {
            report.AppendLine($"{group.Key}: {group.Count()} eventos");
        }
        report.AppendLine();
        report.AppendLine("--- EVENTOS SOSPECHOSOS ---");
        foreach (var log in logs.Where(l => l.IsSuspicious))
        {
            report.AppendLine($"- {log.Timestamp}: {log.ActionType} por {log.UserName} - {log.SuspiciousReason}");
        }

        return report.ToString();
    }
}
