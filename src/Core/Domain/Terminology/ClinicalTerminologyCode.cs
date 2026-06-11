using OS.Domain.Common;

namespace OS.Domain.Terminology;

/// <summary>
/// Código clínico almacenado en repositorio desacoplado (sin catálogos hardcodeados).
/// </summary>
public class ClinicalTerminologyCode : AggregateRoot
{
    public TerminologySystem System { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Display { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Locale { get; set; }
    public bool IsActive { get; set; } = true;
}
