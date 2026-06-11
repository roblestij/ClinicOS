using System;
using OS.Domain.Enums;

namespace OS.Domain.Entities;

/// <summary>
/// Representa la vinculación entre un hardware y una licencia.
/// </summary>
public class HardwareBinding
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string HardwareId { get; set; } = string.Empty;
    public Guid LicenseId { get; set; }
    public DateTime BindingDate { get; set; }
}
