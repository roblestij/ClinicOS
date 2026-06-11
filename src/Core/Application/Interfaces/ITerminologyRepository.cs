using OS.Domain.Terminology;

namespace OS.Application.Interfaces;

public interface ITerminologyRepository
{
    Task<ClinicalTerminologyCode?> FindByCodeAsync(TerminologySystem system, string code, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ClinicalTerminologyCode>> SearchAsync(TerminologySystem system, string query, int maxResults = 50, CancellationToken cancellationToken = default);
    Task<ClinicalTerminologyCode> UpsertAsync(ClinicalTerminologyCode code, CancellationToken cancellationToken = default);
    Task MapEncounterDiagnosisAsync(Guid encounterId, TerminologySystem system, string code, string display, CancellationToken cancellationToken = default);
}
