using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;
using Serilog;

namespace OS.Infrastructure.Services;

/// <summary>
/// Implementación del servicio de retención histórica.
/// </summary>
public class HistoricalRetentionService : IHistoricalRetentionService
{
    private readonly ClinicDbContext _dbContext;
    private readonly IAuditService _auditService;

    public HistoricalRetentionService(ClinicDbContext dbContext, IAuditService auditService)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _auditService = auditService;
    }

    public async Task<HistoricalRetentionReport> GenerateRetentionReportAsync(int retentionYears = 7)
    {
        var report = new HistoricalRetentionReport
        {
            GeneratedAt = DateTime.UtcNow,
            RetentionYears = retentionYears
        };

        var cutoffDate = DateTime.UtcNow.AddYears(-retentionYears);

        // Pacientes
        var patientInfo = await GetEntityRetentionInfoAsync(_dbContext.Patients, cutoffDate, "Patients");
        report.EntityInfos.Add(patientInfo);

        // Expedientes médicos
        var recordInfo = await GetEntityRetentionInfoAsync(_dbContext.MedicalRecords, cutoffDate, "MedicalRecords");
        report.EntityInfos.Add(recordInfo);

        // Citas
        var appointmentInfo = await GetEntityRetentionInfoAsync(_dbContext.Appointments, cutoffDate, "Appointments");
        report.EntityInfos.Add(appointmentInfo);

        // Calcular totales
        report.TotalRecords = report.EntityInfos.Sum(e => e.TotalRecords);
        report.RetainableRecords = report.EntityInfos.Sum(e => e.RetainableRecords);
        report.ExpiringRecords = report.EntityInfos.Sum(e => e.ExpiringRecords);

        Log.Information("Informe de retención histórica generado: {Total} registros, {Expiring} expirando", 
            report.TotalRecords, report.ExpiringRecords);

        await _auditService.LogInfoAsync(
            "HISTORICAL_RETENTION",
            "REPORT_GENERATED",
            $"Informe de retención generado: {report.TotalRecords} registros, {report.ExpiringRecords} expirando",
            null);

        return report;
    }

    public async Task<RetentionSummary> GetRetentionSummaryAsync(int retentionYears = 7)
    {
        var report = await GenerateRetentionReportAsync(retentionYears);

        return new RetentionSummary
        {
            TotalEntities = report.EntityInfos.Count,
            TotalRecords = report.TotalRecords,
            RetainableRecords = report.RetainableRecords,
            ExpiringRecords = report.ExpiringRecords,
            RetentionPercentage = report.TotalRecords > 0 
                ? (double)report.RetainableRecords / report.TotalRecords * 100 
                : 0
        };
    }

    private async Task<EntityRetentionInfo> GetEntityRetentionInfoAsync<T>(
        IQueryable<T> query, 
        DateTime cutoffDate, 
        string entityName) where T : class
    {
        var totalRecords = await query.CountAsync();

        // Intentar obtener registros por fecha de creación
        var retainableRecords = 0;
        var expiringRecords = 0;
        var oldestDate = DateTime.UtcNow;
        var newestDate = DateTime.MinValue;

        try
        {
            // Intentar filtrar por CreatedAt si existe
            var createdAtQuery = query.Where(e => EF.Property<DateTime>(e, "CreatedAt") >= cutoffDate);
            retainableRecords = await createdAtQuery.CountAsync();
            expiringRecords = totalRecords - retainableRecords;

            // Obtener fechas extremas
            var oldest = await query.OrderBy(e => EF.Property<DateTime>(e, "CreatedAt")).FirstOrDefaultAsync();
            var newest = await query.OrderByDescending(e => EF.Property<DateTime>(e, "CreatedAt")).FirstOrDefaultAsync();

            if (oldest != null)
                oldestDate = EF.Property<DateTime>(oldest, "CreatedAt");
            if (newest != null)
                newestDate = EF.Property<DateTime>(newest, "CreatedAt");
        }
        catch
        {
            // Si no tiene CreatedAt, asumir todos como retenibles
            retainableRecords = totalRecords;
            expiringRecords = 0;
        }

        return new EntityRetentionInfo
        {
            EntityName = entityName,
            TotalRecords = totalRecords,
            RetainableRecords = retainableRecords,
            ExpiringRecords = expiringRecords,
            OldestRecordDate = oldestDate,
            NewestRecordDate = newestDate,
            CutoffDate = cutoffDate
        };
    }

    public async Task<HistoricalSeparationResult> ApplyLogicalSeparationAsync(int retentionYears = 7, CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow.AddYears(-retentionYears);
        var result = new HistoricalSeparationResult { CutoffDateUtc = cutoff };
        var existing = await _dbContext.Set<HistoricalRecordSeparation>()
            .Select(s => new { s.EntityType, s.EntityId })
            .ToListAsync(cancellationToken);
        var existingKeys = existing.Select(e => $"{e.EntityType}:{e.EntityId}").ToHashSet(StringComparer.Ordinal);

        await SeparatePatientsAsync(cutoff, existingKeys, result, cancellationToken);
        await SeparateMedicalRecordsAsync(cutoff, existingKeys, result, cancellationToken);
        await SeparateAppointmentsAsync(cutoff, existingKeys, result, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await _auditService.LogInfoAsync(
            "HISTORICAL_RETENTION",
            "LOGICAL_SEPARATION",
            $"Separación lógica aplicada: {result.SeparatedRecords} nuevos, {result.AlreadySeparated} existentes",
            null,
            cancellationToken);

        return result;
    }

    private async Task SeparatePatientsAsync(DateTime cutoff, HashSet<string> existingKeys, HistoricalSeparationResult result, CancellationToken cancellationToken)
    {
        var expired = await _dbContext.Patients.Where(p => p.CreatedAt < cutoff).ToListAsync(cancellationToken);
        foreach (var patient in expired)
        {
            var key = $"Patients:{patient.Id}";
            if (!existingKeys.Add(key))
            {
                result.AlreadySeparated++;
                continue;
            }

            _dbContext.Set<HistoricalRecordSeparation>().Add(new HistoricalRecordSeparation
            {
                EntityType = "Patients",
                EntityId = patient.Id,
                RecordCreatedAtUtc = patient.CreatedAt,
                RetentionYears = 7,
                AwaitingAdministrativeDecision = true
            });
            result.SeparatedRecords++;
        }
    }

    private async Task SeparateMedicalRecordsAsync(DateTime cutoff, HashSet<string> existingKeys, HistoricalSeparationResult result, CancellationToken cancellationToken)
    {
        var expired = await _dbContext.MedicalRecords.Where(m => m.CreatedAt < cutoff).ToListAsync(cancellationToken);
        foreach (var record in expired)
        {
            var key = $"MedicalRecords:{record.Id}";
            if (!existingKeys.Add(key))
            {
                result.AlreadySeparated++;
                continue;
            }

            _dbContext.Set<HistoricalRecordSeparation>().Add(new HistoricalRecordSeparation
            {
                EntityType = "MedicalRecords",
                EntityId = record.Id,
                RecordCreatedAtUtc = record.CreatedAt,
                RetentionYears = 7,
                AwaitingAdministrativeDecision = true
            });
            result.SeparatedRecords++;
        }
    }

    private async Task SeparateAppointmentsAsync(DateTime cutoff, HashSet<string> existingKeys, HistoricalSeparationResult result, CancellationToken cancellationToken)
    {
        var expired = await _dbContext.Appointments.Where(a => a.CreatedAt < cutoff).ToListAsync(cancellationToken);
        foreach (var appointment in expired)
        {
            var key = $"Appointments:{appointment.Id}";
            if (!existingKeys.Add(key))
            {
                result.AlreadySeparated++;
                continue;
            }

            _dbContext.Set<HistoricalRecordSeparation>().Add(new HistoricalRecordSeparation
            {
                EntityType = "Appointments",
                EntityId = appointment.Id,
                RecordCreatedAtUtc = appointment.CreatedAt,
                RetentionYears = 7,
                AwaitingAdministrativeDecision = true
            });
            result.SeparatedRecords++;
        }
    }
}
