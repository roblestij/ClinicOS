using OS.Domain.Common;

namespace OS.Domain.Entities;

public class ClinicalTemplate : AggregateRoot
{
    public Guid SpecialtyProfileId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TemplateType { get; set; } = "SOAP"; // SOAP, Questionnaire, StructuredForm

    // Serialized template definition (JSON, DSL)
    public string Definition { get; set; } = string.Empty;

    // Validation rules expressed in serialized form
    public string ValidationRules { get; set; } = string.Empty;
}
