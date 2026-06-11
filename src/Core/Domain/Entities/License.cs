using System;
using OS.Domain.Enums;

namespace OS.Domain.Entities;

/// <summary>
/// Representa una licencia asignada a un paciente o a una organización.
/// </summary>
public class License
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string LicenseKey { get; set; } = string.Empty;
    public DateTime ExpirationDate { get; set; }
    public Guid PatientId { get; set; }
    public ActivationStatus Status { get; set; } = ActivationStatus.Unknown;
}
