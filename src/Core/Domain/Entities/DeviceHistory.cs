using OS.Domain.Common;
using OS.Domain.Enums;

namespace OS.Domain.Entities;

/// <summary>
/// Registro histórico de cambios en dispositivos autorizados.
/// </summary>
public class DeviceHistory : AggregateRoot
{
    /// <summary>
    /// Obtiene o establece el ID del binding de hardware.
    /// </summary>
    public int HardwareBindingId { get; set; }

    /// <summary>
    /// Obtiene o establece el estado anterior del dispositivo.
    /// </summary>
    public DeviceStatus PreviousStatus { get; set; }

    /// <summary>
    /// Obtiene o establece el nuevo estado del dispositivo.
    /// </summary>
    public DeviceStatus NewStatus { get; set; }

    /// <summary>
    /// Obtiene o establece el ID del usuario que realizó el cambio.
    /// </summary>
    public Guid ChangedByUserId { get; set; }

    /// <summary>
    /// Obtiene o establece la razón del cambio.
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// Obtiene o establece la fecha y hora del cambio.
    /// </summary>
    public DateTime ChangedAtUtc { get; set; }

    /// <summary>
    /// Navegación al binding de hardware.
    /// </summary>
    public HardwareBinding? HardwareBinding { get; set; }
}
