namespace OS.Domain.Entities;

public class ClinicalTemplateDefinition
{
    public IList<ClinicalTemplateSection> Sections { get; set; } = new List<ClinicalTemplateSection>();
    public string TemplateType { get; set; } = "SOAP";
    public string Layout { get; set; } = string.Empty;
}

public class ClinicalTemplateSection
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Layout { get; set; } = string.Empty;
    public int Order { get; set; }
    public IList<ClinicalTemplateField> Fields { get; set; } = new List<ClinicalTemplateField>();
}

public class ClinicalTemplateField
{
    public string Name { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Type { get; set; } = "text";
    public string Widget { get; set; } = string.Empty;
    public string Layout { get; set; } = string.Empty;
    public int Order { get; set; }
    public bool Required { get; set; }
    public string? ValidationRegex { get; set; }
    public string? Condition { get; set; }
    public string? Unit { get; set; }
    public decimal? Min { get; set; }
    public decimal? Max { get; set; }
    public IList<string> Options { get; set; } = new List<string>();
    public IList<ClinicalValidationRuleDefinition> ValidationRules { get; set; } = new List<ClinicalValidationRuleDefinition>();
}

public class SpecialtyRuntimeDefinition
{
    public Guid SpecialtyProfileId { get; set; }
    public string SpecialtyCode { get; set; } = string.Empty;
    public string SpecialtyName { get; set; } = string.Empty;
    public string Theme { get; set; } = string.Empty;
    public IList<ClinicalTemplateDefinition> Templates { get; set; } = new List<ClinicalTemplateDefinition>();
    public IList<ClinicalTemplateField> Fields { get; set; } = new List<ClinicalTemplateField>();
    public IList<ClinicalWidgetDefinition> Widgets { get; set; } = new List<ClinicalWidgetDefinition>();
    public IList<ClinicalValidationRuleDefinition> ValidationRules { get; set; } = new List<ClinicalValidationRuleDefinition>();
    public IList<string> ClinicalRuleBindings { get; set; } = new List<string>();
    public IList<string> PreventiveFollowUpBindings { get; set; } = new List<string>();
    public IDictionary<string, string> PrintTemplates { get; set; } = new Dictionary<string, string>();
}

public class ClinicalWidgetDefinition
{
    public string Name { get; set; } = string.Empty;
    public string WidgetType { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public int Order { get; set; }
    public IDictionary<string, string> Settings { get; set; } = new Dictionary<string, string>();
}

public class ClinicalValidationRuleDefinition
{
    public string FieldName { get; set; } = string.Empty;
    public string RuleType { get; set; } = string.Empty;
    public string Parameter { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string ConditionField { get; set; } = string.Empty;
    public string ConditionValue { get; set; } = string.Empty;
}
