using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Resultado de laboratorio.
/// Contiene los valores de los análisis realizados.
/// </summary>
public class LabResult : AggregateRoot
{
    /// <summary>
    /// ID de la orden de laboratorio.
    /// </summary>
    public Guid LabOrderId { get; set; }

    /// <summary>
    /// ID de la prueba.
    /// </summary>
    public Guid LabTestId { get; set; }

    /// <summary>
    /// Nombre del parámetro analizado.
    /// </summary>
    public string ParameterName { get; set; } = string.Empty;

    /// <summary>
    /// Valor obtenido.
    /// </summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>
    /// Unidad de medida.
    /// </summary>
    public string Unit { get; set; } = string.Empty;

    /// <summary>
    /// Rango de referencia normal.
    /// </summary>
    public string? ReferenceRange { get; set; }

    /// <summary>
    /// Indica si está fuera de rango.
    /// </summary>
    public bool IsAbnormal { get; set; }

    /// <summary>
    /// Notas del resultado.
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// ID del técnico que realizó el análisis.
    /// </summary>
    public Guid PerformedBy { get; set; }

    /// <summary>
    /// Fecha y hora del análisis.
    /// </summary>
    public DateTime AnalysisDate { get; set; }

    /// <summary>
    /// Orden de laboratorio asociada (navegación).
    /// </summary>
    public LabOrder? LabOrder { get; set; }

    /// <summary>
    /// Prueba de laboratorio asociada (navegación).
    /// </summary>
    public LabTest? LabTest { get; set; }

    /// <summary>
    /// Marca como anormal.
    /// </summary>
    public void MarkAsAbnormal()
    {
        IsAbnormal = true;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Marca como normal.
    /// </summary>
    public void MarkAsNormal()
    {
        IsAbnormal = false;
        UpdatedAt = DateTime.UtcNow;
    }
}
