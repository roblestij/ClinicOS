namespace OS.Domain.Interoperability;

/// <summary>
/// Protocolos soportados por la capa de interoperabilidad (bounded context aislado del Clinical Core).
/// </summary>
public static class InteropProtocols
{
    public const string Hl7V2 = "HL7v2";
    public const string FhirR4 = "FHIR-R4";
    public const string Dicom = "DICOM";
    public const string RestApi = "REST";

    public static IReadOnlyList<string> All { get; } =
        new[] { Hl7V2, FhirR4, Dicom, RestApi };
}
