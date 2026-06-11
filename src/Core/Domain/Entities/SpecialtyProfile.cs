using OS.Domain.Common;
using System.Collections.Generic;

namespace OS.Domain.Entities;

public class SpecialtyProfile : AggregateRoot
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Theme { get; set; } = string.Empty;

    // JSON or serialized descriptors for enabled widgets, required/optional fields
    public string EnabledWidgets { get; set; } = string.Empty;
    public string RequiredFields { get; set; } = string.Empty;
    public string OptionalFields { get; set; } = string.Empty;
    public string FieldDefinitions { get; set; } = string.Empty;
    public string LayoutDefinition { get; set; } = string.Empty;
    public string ValidationRules { get; set; } = string.Empty;
    public string TemplateBindings { get; set; } = string.Empty;
    public string ClinicalRuleBindings { get; set; } = string.Empty;
    public string PreventiveFollowUpBindings { get; set; } = string.Empty;
    public string PrintTemplates { get; set; } = string.Empty;
    public string PrintingTemplate { get; set; } = string.Empty;
    public string PrescriptionTemplate { get; set; } = string.Empty;
    public string SignatureRequirements { get; set; } = string.Empty;
}
