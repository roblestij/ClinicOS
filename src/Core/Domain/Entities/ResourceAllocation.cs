using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Asignación de recursos para ingreso de paciente.
/// Gestiona medicamentos, equipos y personal asignados.
/// </summary>
public class ResourceAllocation : AggregateRoot
{
    /// <summary>
    /// ID del ingreso.
    /// </summary>
    public Guid AdmissionId { get; set; }

    /// <summary>
    /// Tipo de recurso (MEDICATION, EQUIPMENT, STAFF).
    /// </summary>
    public string ResourceType { get; set; } = string.Empty;

    /// <summary>
    /// Nombre del recurso.
    /// </summary>
    public string ResourceName { get; set; } = string.Empty;

    /// <summary>
    /// Cantidad asignada.
    /// </summary>
    public decimal Quantity { get; set; }

    /// <summary>
    /// Unidad de medida.
    /// </summary>
    public string Unit { get; set; } = string.Empty;

    /// <summary>
    /// Fecha de asignación.
    /// </summary>
    public DateTime AllocatedAt { get; set; }

    /// <summary>
    /// ID del usuario que asignó el recurso.
    /// </summary>
    public Guid AllocatedBy { get; set; }

    /// <summary>
    /// Notas sobre la asignación.
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Ingreso asociado (navegación).
    /// </summary>
    public InpatientAdmission? Admission { get; set; }

    /// <summary>
    /// Actualiza la cantidad del recurso.
    /// </summary>
    public void UpdateQuantity(decimal newQuantity, string notes)
    {
        Quantity = newQuantity;
        Notes = notes;
        UpdatedAt = DateTime.UtcNow;
    }
}
