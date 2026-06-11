using OS.Domain.Entities;

namespace OS.Application.Interfaces;

public interface IPatientTimelineService
{
    Task<IReadOnlyList<TimelineEvent>> GetUnifiedTimelineAsync(Guid patientId, CancellationToken cancellationToken = default);
}
