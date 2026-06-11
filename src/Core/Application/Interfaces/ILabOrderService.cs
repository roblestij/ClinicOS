using OS.Domain.Entities;

namespace OS.Application.Interfaces;

public interface ILabOrderService
{
    Task<LabOrder> CreateOrderAsync(LabOrder order, IEnumerable<Guid> labTestIds, Guid performedBy, CancellationToken cancellationToken = default);
    Task<LabOrder?> GetOrderAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LabOrder>> GetRecentOrdersAsync(int take = 200, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LabOrder>> GetOrdersByPatientAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task CollectSampleAsync(Guid orderId, Guid performedBy, CancellationToken cancellationToken = default);
    Task AddResultAsync(LabResult result, Guid performedBy, CancellationToken cancellationToken = default);
    Task<LabOrderAttachment> AddAttachmentAsync(Guid orderId, LabOrderAttachment attachment, Guid performedBy, CancellationToken cancellationToken = default);
    Task ReceiveExternalOruAsync(Guid orderId, string hl7OruPayload, Guid performedBy, CancellationToken cancellationToken = default);
}
