using OS.Domain.Common;

namespace OS.Domain.Entities;

public class SpecialtyPackage : AggregateRoot
{
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string SpecialtyCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string RuntimeDefinitionJson { get; set; } = string.Empty;
    public string ClinicalTemplatesJson { get; set; } = string.Empty;
    public string ValidationRulesJson { get; set; } = string.Empty;
    public string CdsRulesJson { get; set; } = string.Empty;
    public bool IsCertified { get; set; }
}
