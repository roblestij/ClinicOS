namespace OS.Domain.Enums;

/// <summary>
/// Estados de dispositivo autorizado.
/// </summary>
public enum DeviceStatus
{
    /// <summary>
    /// Estado desconocido.
    /// </summary>
    Unknown = -1,

    /// <summary>
    /// Dispositivo pendiente de autorización.
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Dispositivo activo.
    /// </summary>
    Active = 1,

    /// <summary>
    /// Dispositivo suspendido.
    /// </summary>
    Suspended = 2,

    /// <summary>
    /// Dispositivo revocado.
    /// </summary>
    Revoked = 3
}
