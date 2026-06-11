using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Interoperability;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Services;

public sealed class LabOrderService : ILabOrderService
{
    private readonly ClinicDbContext _db;
    private readonly IAuditService _audit;
    private readonly IInteroperabilityGateway _interop;

    public LabOrderService(ClinicDbContext db, IAuditService audit, IInteroperabilityGateway interop)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _interop = interop ?? throw new ArgumentNullException(nameof(interop));
    }

    public async Task<LabOrder> CreateOrderAsync(LabOrder order, IEnumerable<Guid> labTestIds, Guid performedBy, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);
        order.RequestDate = order.RequestDate == default ? DateTime.UtcNow : order.RequestDate;
        order.Status = "PENDING";

        foreach (var testId in labTestIds.Distinct())
        {
            order.LabOrderTests.Add(new LabOrderTest { LabTestId = testId });
        }

        _db.LabOrders.Add(order);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("LAB", "ORDER_CREATED", $"Lab order {order.Id}", performedBy);
        return order;
    }

    public async Task<LabOrder?> GetOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        return await _db.LabOrders
            .Include(o => o.LabOrderTests)
            .Include(o => o.LabResults)
            .Include(o => o.Attachments)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);
    }

    public async Task<IReadOnlyList<LabOrder>> GetOrdersByPatientAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        return await _db.LabOrders
            .Where(o => o.PatientId == patientId)
            .OrderByDescending(o => o.RequestDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LabOrder>> GetRecentOrdersAsync(int take = 200, CancellationToken cancellationToken = default)
    {
        return await _db.LabOrders
            .AsNoTracking()
            .Include(o => o.Patient)
            .Include(o => o.LabResults)
            .OrderByDescending(o => o.RequestDate)
            .Take(Math.Clamp(take, 1, 500))
            .ToListAsync(cancellationToken);
    }

    public async Task CollectSampleAsync(Guid orderId, Guid performedBy, CancellationToken cancellationToken = default)
    {
        var order = await _db.LabOrders.FindAsync(new object[] { orderId }, cancellationToken)
            ?? throw new InvalidOperationException("Lab order not found.");
        order.MarkSampleCollected();
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("LAB", "SAMPLE_COLLECTED", orderId.ToString(), performedBy);
    }

    public async Task AddResultAsync(LabResult result, Guid performedBy, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(result);
        result.PerformedBy = performedBy;
        result.AnalysisDate = result.AnalysisDate == default ? DateTime.UtcNow : result.AnalysisDate;
        _db.LabResults.Add(result);

        var order = await _db.LabOrders.FindAsync(new object[] { result.LabOrderId }, cancellationToken);
        if (order is not null && order.Status != "COMPLETED")
            order.StartProcessing();

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("LAB", "RESULT_ADDED", result.LabOrderId.ToString(), performedBy);
    }

    public async Task<LabOrderAttachment> AddAttachmentAsync(Guid orderId, LabOrderAttachment attachment, Guid performedBy, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(attachment);
        attachment.LabOrderId = orderId;
        _db.Set<LabOrderAttachment>().Add(attachment);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("LAB", "ATTACHMENT_ADDED", orderId.ToString(), performedBy);
        return attachment;
    }

    public async Task ReceiveExternalOruAsync(Guid orderId, string hl7OruPayload, Guid performedBy, CancellationToken cancellationToken = default)
    {
        await _interop.SendHl7V2Async("ORU^R01", hl7OruPayload, null, cancellationToken);
        await AddAttachmentAsync(orderId, new LabOrderAttachment
        {
            FileName = $"ORU_{orderId:N}.hl7",
            ContentType = "application/hl7-v2",
            StoragePath = "interop/oru",
            SourceSystem = InteropProtocols.Hl7V2
        }, performedBy, cancellationToken);
    }
}
