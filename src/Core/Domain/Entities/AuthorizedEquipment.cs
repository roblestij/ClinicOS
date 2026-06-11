namespace OS.Domain.Entities;

/// <summary>
/// Representa un equipo (nodo) autorizado en la red LAN del hospital.
/// Solo los equipos listados aquí pueden conectarse y operar con permisos de usuario.
/// </summary>
public sealed class AuthorizedEquipment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Nombre de la computadora/máquina (ej. "Dr-Cardiology-01")
    /// </summary>
    public string MachineName { get; set; } = string.Empty;

    /// <summary>
    /// Hardware ID del equipo (HWID) - SHA256 del CPU + Motherboard ID
    /// Usado para validación criptográfica de identidad de máquina
    /// </summary>
    public string HWID { get; set; } = string.Empty;

    /// <summary>
    /// Fecha y hora UTC de autorización
    /// </summary>
    public DateTime AuthorizedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// ID del usuario (doctor/staff) asignado a este equipo
    /// Null si aún no está asignado a un usuario específico
    /// </summary>
    public Guid? AssignedUserId { get; set; }

    /// <summary>
    /// Indica si este equipo está activo y puede conectarse
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Nota del administrador sobre la autorización (ej. "Consultorio 3 - Cardiología")
    /// </summary>
    public string? AdminNote { get; set; }

    /// <summary>
    /// Última conexión de este equipo (para auditoría)
    /// </summary>
    public DateTime? LastConnectedUtc { get; set; }
}
