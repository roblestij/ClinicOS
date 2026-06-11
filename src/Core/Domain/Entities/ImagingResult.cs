using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Resultado de imagenología.
/// Contiene los hallazgos y conclusiones de los estudios de imagen.
/// </summary>
public class ImagingResult : AggregateRoot
{
    /// <summary>
    /// ID de la orden de imagenología.
    /// </summary>
    public Guid ImagingOrderId { get; set; }

    /// <summary>
    /// ID del estudio.
    /// </summary>
    public Guid ImagingStudyId { get; set; }

    /// <summary>
    /// Hallazgos del estudio.
    /// </summary>
    public string Findings { get; set; } = string.Empty;

    /// <summary>
    /// Conclusiones del estudio.
    /// </summary>
    public string Conclusions { get; set; } = string.Empty;

    /// <summary>
    /// Ruta del archivo de imagen (opcional).
    /// </summary>
    public string? ImageFilePath { get; set; }

    /// <summary>
    /// ID del radiólogo que interpretó el estudio.
    /// </summary>
    public Guid InterpretedBy { get; set; }

    /// <summary>
    /// Fecha y hora de interpretación.
    /// </summary>
    public DateTime InterpretationDate { get; set; }

    /// <summary>
    /// Notas adicionales.
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Orden de imagenología asociada (navegación).
    /// </summary>
    public ImagingOrder? ImagingOrder { get; set; }

    /// <summary>
    /// Estudio de imagenología asociado (navegación).
    /// </summary>
    public ImagingStudy? ImagingStudy { get; set; }

    /// <summary>
    /// Agrega hallazgos.
    /// </summary>
    public void AddFindings(string findings)
    {
        Findings = string.IsNullOrEmpty(Findings) 
            ? findings 
            : $"{Findings}\n\n{findings}";
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Agrega conclusiones.
    /// </summary>
    public void AddConclusions(string conclusions)
    {
        Conclusions = string.IsNullOrEmpty(Conclusions) 
            ? conclusions 
            : $"{Conclusions}\n\n{conclusions}";
        UpdatedAt = DateTime.UtcNow;
    }
}
