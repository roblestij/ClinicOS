using OS.Domain.Entities;

namespace OS.Application.Interfaces;

public interface IImagingOrderService
{
    Task<ImagingOrder> CreateOrderAsync(ImagingOrder order, IEnumerable<Guid> imagingStudyIds, Guid performedBy, CancellationToken cancellationToken = default);
    Task<ImagingOrder?> GetOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ImagingOrder>> GetRecentOrdersAsync(int take = 200, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ImagingOrder>> GetOrdersByPatientAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task ScheduleStudyAsync(Guid orderId, DateTime scheduledDate, Guid performedBy, CancellationToken cancellationToken = default);
    Task<ImagingResult> AddReportAsync(ImagingResult result, Guid performedBy, CancellationToken cancellationToken = default);
    Task<ImagingDicomReference> LinkDicomReferenceAsync(ImagingDicomReference reference, Guid performedBy, CancellationToken cancellationToken = default);
}
