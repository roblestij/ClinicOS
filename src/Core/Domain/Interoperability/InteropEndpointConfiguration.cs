using OS.Domain.Common;

namespace OS.Domain.Interoperability;

/// <summary>
/// Configuración administrativa de un endpoint de interoperabilidad (HL7, FHIR, DICOM, REST).
/// </summary>
public class InteropEndpointConfiguration : AggregateRoot
{
    public string Protocol { get; set; } = InteropProtocols.Hl7V2;
    public string EndpointUrl { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public string? ApplicationEntity { get; set; }
    public string? SettingsJson { get; set; }
    public string? Notes { get; set; }
}
