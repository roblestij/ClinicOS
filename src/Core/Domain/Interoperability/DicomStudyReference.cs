using OS.Domain.Common;

namespace OS.Domain.Interoperability;

/// <summary>
/// Referencia DICOM/PACS desacoplada del visor y del Clinical Core.
/// </summary>
public class DicomStudyReference : AggregateRoot
{
    public Guid? ImagingOrderId { get; set; }
    public Guid? PatientId { get; set; }
    public string StudyInstanceUid { get; set; } = string.Empty;
    public string? SeriesInstanceUid { get; set; }
    public string? SopInstanceUid { get; set; }
    public string Modality { get; set; } = string.Empty;
    public string? PacsEndpoint { get; set; }
    public string? AccessionNumber { get; set; }
}
