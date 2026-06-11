using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Referencia DICOM vinculada a una orden/resultado de imagenología (infraestructura, sin visor).
/// </summary>
public class ImagingDicomReference : AggregateRoot
{
    public Guid ImagingOrderId { get; set; }
    public Guid? ImagingResultId { get; set; }
    public string StudyInstanceUid { get; set; } = string.Empty;
    public string? SeriesInstanceUid { get; set; }
    public string Modality { get; set; } = string.Empty;
    public string? PacsEndpoint { get; set; }
    public ImagingOrder? ImagingOrder { get; set; }
}
