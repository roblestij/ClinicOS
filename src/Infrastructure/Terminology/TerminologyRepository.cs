using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Terminology;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Terminology;

public sealed class TerminologyRepository : ITerminologyRepository
{
    private readonly ClinicDbContext _db;
    private readonly IAuditService _audit;

    public TerminologyRepository(ClinicDbContext db, IAuditService audit)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
    }

    public async Task<ClinicalTerminologyCode?> FindByCodeAsync(TerminologySystem system, string code, CancellationToken cancellationToken = default)
    {
        return await _db.Set<ClinicalTerminologyCode>()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.System == system && c.Code == code && c.IsActive, cancellationToken);
    }

    public async Task<IReadOnlyList<ClinicalTerminologyCode>> SearchAsync(TerminologySystem system, string query, int maxResults = 50, CancellationToken cancellationToken = default)
    {
        var q = _db.Set<ClinicalTerminologyCode>().AsNoTracking().Where(c => c.System == system && c.IsActive);
        if (!string.IsNullOrWhiteSpace(query))
        {
            q = q.Where(c => c.Code.Contains(query) || c.Display.Contains(query));
        }

        return await q.OrderBy(c => c.Code).Take(maxResults).ToListAsync(cancellationToken);
    }

    public async Task<ClinicalTerminologyCode> UpsertAsync(ClinicalTerminologyCode code, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(code);
        var existing = await _db.Set<ClinicalTerminologyCode>()
            .FirstOrDefaultAsync(c => c.System == code.System && c.Code == code.Code, cancellationToken);

        if (existing is null)
        {
            _db.Set<ClinicalTerminologyCode>().Add(code);
        }
        else
        {
            existing.Display = code.Display;
            existing.Description = code.Description;
            existing.Locale = code.Locale;
            existing.IsActive = code.IsActive;
            existing.UpdatedAt = DateTime.UtcNow;
            code = existing;
        }

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("TERMINOLOGY", "UPSERT", $"{code.System}:{code.Code}", null);
        return code;
    }

    public async Task MapEncounterDiagnosisAsync(Guid encounterId, TerminologySystem system, string code, string display, CancellationToken cancellationToken = default)
    {
        await UpsertAsync(new ClinicalTerminologyCode
        {
            System = system,
            Code = code,
            Display = display,
            IsActive = true
        }, cancellationToken);

        var encounter = await _db.ClinicalEncounters.FindAsync(new object[] { encounterId }, cancellationToken);
        if (encounter is null)
            throw new InvalidOperationException("Encounter not found.");

        var coded = $"[{system}:{code}] {display}";
        if (!encounter.Diagnoses.Contains(coded, StringComparer.OrdinalIgnoreCase))
            encounter.Diagnoses.Add(coded);

        await _db.SaveChangesAsync(cancellationToken);
    }
}
