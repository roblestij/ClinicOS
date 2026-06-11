using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Services;

public sealed class ImagingOrderService : IImagingOrderService
{
    private readonly ClinicDbContext _db;
    private readonly IAuditService _audit;
    private readonly IInteroperabilityGateway _interop;

    public ImagingOrderService(ClinicDbContext db, IAuditService audit, IInteroperabilityGateway interop)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _audit = audit ?? throw new ArgumentNullException(nameof(audit));
        _interop = interop ?? throw new ArgumentNullException(nameof(interop));
    }

    public async Task<ImagingOrder> CreateOrderAsync(ImagingOrder order, IEnumerable<Guid> imagingStudyIds, Guid performedBy, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(order);
        order.RequestDate = order.RequestDate == default ? DateTime.UtcNow : order.RequestDate;
        order.Status = "PENDING";

        foreach (var studyId in imagingStudyIds.Distinct())
        {
            order.ImagingOrderStudies.Add(new ImagingOrderStudy { ImagingStudyId = studyId });
        }

        _db.ImagingOrders.Add(order);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("IMAGING", "ORDER_CREATED", order.Id.ToString(), performedBy);
        return order;
    }

    public async Task<ImagingOrder?> GetOrderAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        return await _db.ImagingOrders
            .Include(o => o.ImagingOrderStudies)
            .Include(o => o.ImagingResults)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);
    }

    public async Task<IReadOnlyList<ImagingOrder>> GetOrdersByPatientAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        return await _db.ImagingOrders
            .Where(o => o.PatientId == patientId)
            .OrderByDescending(o => o.RequestDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ImagingOrder>> GetRecentOrdersAsync(int take = 200, CancellationToken cancellationToken = default)
    {
        return await _db.ImagingOrders
            .AsNoTracking()
            .Include(o => o.Patient)
            .Include(o => o.ImagingResults)
            .OrderByDescending(o => o.RequestDate)
            .Take(Math.Clamp(take, 1, 500))
            .ToListAsync(cancellationToken);
    }

    public async Task ScheduleStudyAsync(Guid orderId, DateTime scheduledDate, Guid performedBy, CancellationToken cancellationToken = default)
    {
        var order = await _db.ImagingOrders.FindAsync(new object[] { orderId }, cancellationToken)
            ?? throw new InvalidOperationException("Imaging order not found.");
        order.Schedule(scheduledDate);
        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("IMAGING", "SCHEDULED", orderId.ToString(), performedBy);
    }

    public async Task<ImagingResult> AddReportAsync(ImagingResult result, Guid performedBy, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(result);
        result.InterpretedBy = performedBy;
        result.InterpretationDate = result.InterpretationDate == default ? DateTime.UtcNow : result.InterpretationDate;
        _db.ImagingResults.Add(result);

        var order = await _db.ImagingOrders.FindAsync(new object[] { result.ImagingOrderId }, cancellationToken);
        order?.Complete();

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("IMAGING", "REPORT_ADDED", result.ImagingOrderId.ToString(), performedBy);
        return result;
    }

    public async Task<ImagingDicomReference> LinkDicomReferenceAsync(ImagingDicomReference reference, Guid performedBy, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reference);
        _db.Set<ImagingDicomReference>().Add(reference);

        await _interop.RegisterDicomStudyAsync(new OS.Domain.Interoperability.DicomStudyReference
        {
            ImagingOrderId = reference.ImagingOrderId,
            StudyInstanceUid = reference.StudyInstanceUid,
            SeriesInstanceUid = reference.SeriesInstanceUid,
            Modality = reference.Modality,
            PacsEndpoint = reference.PacsEndpoint
        }, cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);
        await _audit.LogInfoAsync("IMAGING", "DICOM_LINKED", reference.StudyInstanceUid, performedBy);
        return reference;
    }
}
