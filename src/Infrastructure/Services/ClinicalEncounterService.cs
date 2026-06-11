using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace OS.Infrastructure.Services;

public class ClinicalEncounterService : IClinicalEncounterService
{
    private readonly ClinicDbContext _dbContext;
    private readonly IClinicalAlertService _alertService;
    private readonly IClinicalRuleService _ruleService;
    private readonly IPreventiveFollowUpService _followUpService;
    private readonly IPatientChartService _patientChartService;

    public ClinicalEncounterService(
        ClinicDbContext dbContext,
        IClinicalAlertService alertService,
        IClinicalRuleService ruleService,
        IPreventiveFollowUpService followUpService,
        IPatientChartService patientChartService)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _alertService = alertService ?? throw new ArgumentNullException(nameof(alertService));
        _ruleService = ruleService ?? throw new ArgumentNullException(nameof(ruleService));
        _followUpService = followUpService ?? throw new ArgumentNullException(nameof(followUpService));
        _patientChartService = patientChartService ?? throw new ArgumentNullException(nameof(patientChartService));
    }

    public ClinicalEncounterService(
        ClinicDbContext dbContext,
        IClinicalAlertService alertService,
        IClinicalRuleService ruleService,
        IPatientChartService patientChartService)
        : this(
            dbContext,
            alertService,
            ruleService,
            alertService as IPreventiveFollowUpService ?? new NoOpPreventiveFollowUpService(),
            patientChartService)
    {
    }

    public ClinicalEncounterService(ClinicDbContext dbContext)
        : this(
            dbContext,
            new NoOpClinicalAlertService(),
            new NoOpClinicalRuleService(),
            new NoOpPreventiveFollowUpService(),
            new NoOpPatientChartService())
    {
    }

    public Task<ClinicalEncounter> CreateAsync(ClinicalEncounter encounter)
    {
        if (encounter == null) throw new ArgumentNullException(nameof(encounter));
        _dbContext.Add(encounter);
        _dbContext.SaveChangesAsync().GetAwaiter().GetResult();
        return Task.FromResult(encounter);
    }

    public Task<IEnumerable<ClinicalEncounter>> GetByPatientAsync(Guid patientId)
    {
        return Task.FromResult<IEnumerable<ClinicalEncounter>>(_dbContext.ClinicalEncounters.Where(e => e.PatientId == patientId).ToList());
    }

    public Task<ClinicalEncounter?> GetByIdAsync(Guid id)
    {
        var ent = _dbContext.ClinicalEncounters.Find(id);
        return Task.FromResult(ent);
    }

    public Task OpenAsync(Guid encounterId, Guid performedBy)
    {
        var e = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");
        e.OpenEncounter();
        _dbContext.SaveChangesAsync().GetAwaiter().GetResult();

        EvaluateEncounterAlerts(e.PatientId, performedBy);
        return Task.CompletedTask;
    }

    private void EvaluateEncounterAlerts(Guid patientId, Guid performedBy)
    {
        _ruleService.EvaluateRulesAsync(patientId, performedBy).GetAwaiter().GetResult();
        _followUpService.GeneratePreventiveFollowUpAlertsAsync(patientId, performedBy).GetAwaiter().GetResult();
    }

    public Task CloseAsync(Guid encounterId, Guid performedBy)
    {
        var e = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");
        e.CloseEncounter();
        _dbContext.SaveChangesAsync().GetAwaiter().GetResult();
        return Task.CompletedTask;
    }

    public Task AddDiagnosisAsync(Guid encounterId, string diagnosis, Guid performedBy)
    {
        var e = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");
        e.AddDiagnosis(diagnosis);
        _dbContext.SaveChangesAsync().GetAwaiter().GetResult();
        return Task.CompletedTask;
    }

    public Task RemoveDiagnosisAsync(Guid encounterId, string diagnosis, Guid performedBy)
    {
        var e = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");
        e.RemoveDiagnosis(diagnosis);
        _dbContext.SaveChangesAsync().GetAwaiter().GetResult();
        return Task.CompletedTask;
    }

    public Task AddPrescriptionAsync(Guid encounterId, string prescription, Guid performedBy)
    {
        var e = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");

        var warnings = ValidatePrescriptionAsync(encounterId, prescription).GetAwaiter().GetResult();
        if (warnings != null)
        {
            foreach (var warning in warnings)
            {
                _alertService.CreateAlertAsync(new ClinicalAlert
                {
                    PatientId = e.PatientId,
                    AlertType = ClinicalAlertType.MedicationWarning.Name,
                    Message = warning,
                    Status = "Pending",
                    Result = prescription
                }, performedBy).GetAwaiter().GetResult();
            }
        }

        e.AddPrescription(prescription);
        _dbContext.SaveChangesAsync().GetAwaiter().GetResult();
        return Task.CompletedTask;
    }

    public Task<IEnumerable<string>> ValidatePrescriptionAsync(Guid encounterId, string prescription)
    {
        var encounter = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");
        var chart = _patientChartService.BuildPatientChartAsync(encounter.PatientId).GetAwaiter().GetResult();
        var warnings = new List<string>();

        if (string.IsNullOrWhiteSpace(prescription))
            return Task.FromResult<IEnumerable<string>>(warnings);

        foreach (var allergy in chart.Allergies)
        {
            if (IsMedicationMentioned(prescription, allergy.Substance) || IsMedicationMentioned(prescription, allergy.Reaction))
                warnings.Add($"Prescripción potencialmente incompatible con alergia conocida: {allergy.Substance}.");
        }

        foreach (var activeMedication in chart.ActiveMedications)
        {
            if (IsMedicationMentioned(prescription, activeMedication.Medication))
                warnings.Add($"Prescripción duplicada o interactiva con medicamento activo: {activeMedication.Medication}.");
        }

        foreach (var existing in chart.Prescriptions)
        {
            if (IsMedicationMentioned(prescription, existing))
                warnings.Add($"El medicamento ya está registrado en la consulta: {existing}.");
        }

        return Task.FromResult<IEnumerable<string>>(warnings.Distinct(StringComparer.OrdinalIgnoreCase).ToList());
    }

    public Task RemovePrescriptionAsync(Guid encounterId, string prescription, Guid performedBy)
    {
        var e = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");
        e.RemovePrescription(prescription);
        _dbContext.SaveChangesAsync().GetAwaiter().GetResult();
        return Task.CompletedTask;
    }

    public Task AttachDocumentAsync(Guid encounterId, string documentReference, Guid performedBy)
    {
        var e = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");
        e.AttachDocument(documentReference);
        _dbContext.SaveChangesAsync().GetAwaiter().GetResult();
        return Task.CompletedTask;
    }

    public Task DetachDocumentAsync(Guid encounterId, string documentReference, Guid performedBy)
    {
        var e = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");
        e.DetachDocument(documentReference);
        _dbContext.SaveChangesAsync().GetAwaiter().GetResult();
        return Task.CompletedTask;
    }

    public Task AddClinicalNoteAsync(Guid encounterId, string note, Guid performedBy)
    {
        var e = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");
        e.AddClinicalNote(note);
        _dbContext.SaveChangesAsync().GetAwaiter().GetResult();
        return Task.CompletedTask;
    }

    public Task UpdateSoapAsync(Guid encounterId, string subjective, string objective, string assessment, string plan, Guid performedBy)
    {
        var e = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");
        e.UpdateSoap(subjective, objective, assessment, plan);
        _dbContext.SaveChangesAsync().GetAwaiter().GetResult();
        return Task.CompletedTask;
    }

    public Task SignAsync(Guid encounterId, Guid signerUserId)
    {
        var e = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");
        e.SignEncounter(signerUserId);
        _dbContext.SaveChangesAsync().GetAwaiter().GetResult();
        return Task.CompletedTask;
    }

    public Task InvalidateSignatureAsync(Guid encounterId, Guid performedBy)
    {
        var e = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");
        e.InvalidateSignature(performedBy);
        _dbContext.SaveChangesAsync().GetAwaiter().GetResult();
        return Task.CompletedTask;
    }

    public Task<IEnumerable<EncounterExtension>> GetExtensionsAsync(Guid encounterId)
    {
        var extensions = _dbContext.EncounterExtensions.Where(x => x.EncounterId == encounterId).ToList();
        return Task.FromResult<IEnumerable<EncounterExtension>>(extensions);
    }

    public Task AddExtensionAsync(Guid encounterId, EncounterExtension extension)
    {
        if (extension == null) throw new ArgumentNullException(nameof(extension));
        if (extension.EncounterId != encounterId) extension.EncounterId = encounterId;
        _dbContext.EncounterExtensions.Add(extension);
        _dbContext.SaveChangesAsync().GetAwaiter().GetResult();
        return Task.CompletedTask;
    }

    public Task<ClinicalTemplateDefinition> GetTemplateDefinitionAsync(Guid templateId)
    {
        var template = _dbContext.ClinicalTemplates.Find(templateId) ?? throw new InvalidOperationException("Template not found");
        return Task.FromResult(ParseTemplateDefinition(template.Definition));
    }

    public Task<IDictionary<string, string?>> GetTemplateValuesAsync(Guid encounterId, Guid templateId)
    {
        var extensionType = GetTemplateExtensionType(templateId);
        var extension = _dbContext.EncounterExtensions
            .FirstOrDefault(x => x.EncounterId == encounterId && x.ExtensionType == extensionType);
        if (extension == null)
        {
            return Task.FromResult<IDictionary<string, string?>>(new Dictionary<string, string?>());
        }

        var values = JsonSerializer.Deserialize<Dictionary<string, string?>>(extension.Data);
        return Task.FromResult<IDictionary<string, string?>>(values ?? new Dictionary<string, string?>());
    }

    public Task ApplyTemplateValuesAsync(Guid encounterId, Guid templateId, IDictionary<string, string?> values)
    {
        if (values == null) throw new ArgumentNullException(nameof(values));
        var encounter = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");
        var template = _dbContext.ClinicalTemplates.Find(templateId) ?? throw new InvalidOperationException("Template not found");

        var definition = ParseTemplateDefinition(template.Definition);
        ValidateTemplateValues(definition, values);

        var extensionType = GetTemplateExtensionType(templateId);
        var existing = _dbContext.EncounterExtensions
            .FirstOrDefault(x => x.EncounterId == encounterId && x.ExtensionType == extensionType);
        var payload = JsonSerializer.Serialize(values);
        if (existing == null)
        {
            _dbContext.EncounterExtensions.Add(new EncounterExtension
            {
                EncounterId = encounterId,
                ExtensionType = extensionType,
                Data = payload
            });
        }
        else
        {
            existing.Data = payload;
            _dbContext.EncounterExtensions.Update(existing);
        }

        _dbContext.SaveChangesAsync().GetAwaiter().GetResult();
        return Task.CompletedTask;
    }

    public Task<SpecialtyRuntimeDefinition> GetSpecialtyRuntimeDefinitionAsync(Guid encounterId)
    {
        var encounter = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");
        var profile = _dbContext.SpecialtyProfiles.Find(encounter.SpecialtyProfileId) ?? throw new InvalidOperationException("Specialty profile not found");
        var templates = _dbContext.ClinicalTemplates
            .Where(x => x.SpecialtyProfileId == profile.Id)
            .OrderBy(x => x.Name)
            .ToList();

        var runtime = BuildSpecialtyRuntimeDefinition(profile, templates);
        return Task.FromResult(runtime);
    }

    public Task<IDictionary<string, string?>> GetSpecialtyFieldValuesAsync(Guid encounterId)
    {
        var extension = _dbContext.EncounterExtensions
            .FirstOrDefault(x => x.EncounterId == encounterId && x.ExtensionType == SpecialtyRuntimeExtensionType);
        if (extension == null)
        {
            return Task.FromResult<IDictionary<string, string?>>(new Dictionary<string, string?>());
        }

        var values = JsonSerializer.Deserialize<Dictionary<string, string?>>(extension.Data);
        return Task.FromResult<IDictionary<string, string?>>(values ?? new Dictionary<string, string?>());
    }

    public Task ApplySpecialtyFieldValuesAsync(Guid encounterId, IDictionary<string, string?> values)
    {
        if (values == null) throw new ArgumentNullException(nameof(values));
        _ = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");
        ValidateSpecialtyFieldValuesAsync(encounterId, values).GetAwaiter().GetResult();

        var payload = JsonSerializer.Serialize(values);
        var existing = _dbContext.EncounterExtensions
            .FirstOrDefault(x => x.EncounterId == encounterId && x.ExtensionType == SpecialtyRuntimeExtensionType);

        if (existing == null)
        {
            _dbContext.EncounterExtensions.Add(new EncounterExtension
            {
                EncounterId = encounterId,
                ExtensionType = SpecialtyRuntimeExtensionType,
                Data = payload
            });
        }
        else
        {
            existing.Data = payload;
            _dbContext.EncounterExtensions.Update(existing);
        }

        _dbContext.SaveChangesAsync().GetAwaiter().GetResult();
        return Task.CompletedTask;
    }

    public Task ValidateSpecialtyFieldValuesAsync(Guid encounterId, IDictionary<string, string?> values)
    {
        if (values == null) throw new ArgumentNullException(nameof(values));
        var runtime = GetSpecialtyRuntimeDefinitionAsync(encounterId).GetAwaiter().GetResult();
        ValidateDynamicValues(runtime.Fields, runtime.ValidationRules, values);
        return Task.CompletedTask;
    }

    public Task<string> RenderPrintTemplateAsync(Guid encounterId, string templateType)
    {
        var encounter = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");
        var runtime = GetSpecialtyRuntimeDefinitionAsync(encounterId).GetAwaiter().GetResult();
        var values = GetSpecialtyFieldValuesAsync(encounterId).GetAwaiter().GetResult();
        var key = string.IsNullOrWhiteSpace(templateType) ? "Note" : templateType.Trim();

        if (!runtime.PrintTemplates.TryGetValue(key, out var template) &&
            !runtime.PrintTemplates.TryGetValue(key.ToLowerInvariant(), out template))
        {
            template = key.Equals("Prescription", StringComparison.OrdinalIgnoreCase)
                ? "{{Prescriptions}}"
                : "{{ChiefComplaint}}\n{{SoapSubjective}}\n{{SoapObjective}}\n{{SoapAssessment}}\n{{SoapPlan}}";
        }

        var tokens = new Dictionary<string, string?>(values, StringComparer.OrdinalIgnoreCase)
        {
            ["EncounterId"] = encounter.Id.ToString(),
            ["PatientId"] = encounter.PatientId.ToString(),
            ["ProviderId"] = encounter.ProviderId.ToString(),
            ["ChiefComplaint"] = encounter.ChiefComplaint,
            ["HistoryPresentIllness"] = encounter.HistoryPresentIllness,
            ["SoapSubjective"] = encounter.SoapSubjective,
            ["SoapObjective"] = encounter.SoapObjective,
            ["SoapAssessment"] = encounter.SoapAssessment,
            ["SoapPlan"] = encounter.SoapPlan,
            ["Diagnoses"] = string.Join(", ", encounter.Diagnoses),
            ["Prescriptions"] = string.Join("\n", encounter.Prescriptions),
            ["ClinicalNotes"] = string.Join("\n", encounter.ClinicalNotes)
        };

        return Task.FromResult(RenderTokens(template, tokens));
    }

    public Task ValidateAgainstSpecialtyProfileAsync(Guid encounterId)
    {
        var encounter = _dbContext.ClinicalEncounters.Find(encounterId) ?? throw new InvalidOperationException("Encounter not found");
        var profile = _dbContext.SpecialtyProfiles.Find(encounter.SpecialtyProfileId);
        if (profile == null) return Task.CompletedTask;

        var requiredFields = ParseFieldList(profile.RequiredFields);
        foreach (var field in requiredFields)
        {
            if (!HasEncounterValue(encounter, field))
                throw new InvalidOperationException($"Required field '{field}' is missing for this encounter.");
        }

        if (!string.IsNullOrWhiteSpace(profile.SignatureRequirements) && profile.SignatureRequirements.Contains("Signed", StringComparison.OrdinalIgnoreCase) && !encounter.IsSigned)
        {
            throw new InvalidOperationException("Encounter must be signed to satisfy specialty profile requirements.");
        }

        var specialtyValues = new Dictionary<string, string?>(GetEncounterFieldValues(encounter), StringComparer.OrdinalIgnoreCase);
        foreach (var value in GetSpecialtyFieldValuesAsync(encounterId).GetAwaiter().GetResult())
        {
            specialtyValues[value.Key] = value.Value;
        }

        var runtime = GetSpecialtyRuntimeDefinitionAsync(encounterId).GetAwaiter().GetResult();
        ValidateDynamicValues(runtime.Fields, runtime.ValidationRules, specialtyValues);

        return Task.CompletedTask;
    }

    private const string SpecialtyRuntimeExtensionType = "SPECIALTY:RUNTIME";

    private static SpecialtyRuntimeDefinition BuildSpecialtyRuntimeDefinition(SpecialtyProfile profile, IEnumerable<ClinicalTemplate> templates)
    {
        var runtime = new SpecialtyRuntimeDefinition
        {
            SpecialtyProfileId = profile.Id,
            SpecialtyCode = profile.Code,
            SpecialtyName = profile.Name,
            Theme = profile.Theme,
            ClinicalRuleBindings = ParseFieldList(profile.ClinicalRuleBindings).ToList(),
            PreventiveFollowUpBindings = ParseFieldList(profile.PreventiveFollowUpBindings).ToList(),
            PrintTemplates = ParseStringDictionary(profile.PrintTemplates)
        };

        if (!string.IsNullOrWhiteSpace(profile.PrintingTemplate) && !runtime.PrintTemplates.ContainsKey("Note"))
            runtime.PrintTemplates["Note"] = profile.PrintingTemplate;
        if (!string.IsNullOrWhiteSpace(profile.PrescriptionTemplate) && !runtime.PrintTemplates.ContainsKey("Prescription"))
            runtime.PrintTemplates["Prescription"] = profile.PrescriptionTemplate;

        runtime.Fields = ParseFieldDefinitions(profile.FieldDefinitions).ToList();
        runtime.ValidationRules = ParseValidationRules(profile.ValidationRules).ToList();
        runtime.Widgets = ParseWidgetDefinitions(profile.EnabledWidgets).ToList();

        foreach (var requiredField in ParseFieldList(profile.RequiredFields))
        {
            var field = runtime.Fields.FirstOrDefault(x => x.Name.Equals(requiredField, StringComparison.OrdinalIgnoreCase));
            if (field == null)
            {
                runtime.Fields.Add(new ClinicalTemplateField
                {
                    Name = requiredField,
                    Label = requiredField,
                    Required = true
                });
            }
            else
            {
                field.Required = true;
            }
        }

        foreach (var optionalField in ParseFieldList(profile.OptionalFields))
        {
            if (!runtime.Fields.Any(x => x.Name.Equals(optionalField, StringComparison.OrdinalIgnoreCase)))
            {
                runtime.Fields.Add(new ClinicalTemplateField
                {
                    Name = optionalField,
                    Label = optionalField
                });
            }
        }

        foreach (var template in templates)
        {
            var definition = ParseTemplateDefinition(template.Definition);
            definition.TemplateType = string.IsNullOrWhiteSpace(template.TemplateType) ? "SOAP" : template.TemplateType;
            runtime.Templates.Add(definition);
            foreach (var field in definition.Sections.SelectMany(x => x.Fields))
            {
                if (!runtime.Fields.Any(x => x.Name.Equals(field.Name, StringComparison.OrdinalIgnoreCase)))
                    runtime.Fields.Add(field);
            }
            foreach (var rule in ParseValidationRules(template.ValidationRules))
            {
                runtime.ValidationRules.Add(rule);
            }
        }

        return runtime;
    }

    private static void ValidateDynamicValues(
        IEnumerable<ClinicalTemplateField> fields,
        IEnumerable<ClinicalValidationRuleDefinition> runtimeRules,
        IDictionary<string, string?> values)
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        var normalized = new Dictionary<string, string?>(values, comparer);
        var fieldList = fields.ToList();
        var rules = runtimeRules.ToList();

        foreach (var field in fieldList)
        {
            if (!string.IsNullOrWhiteSpace(field.Condition) && !IsConditionSatisfied(field.Condition, normalized))
                continue;

            if (field.Required && IsMissing(normalized, field.Name))
                throw new InvalidOperationException($"Template field '{field.Name}' is required.");

            if (!IsMissing(normalized, field.Name))
            {
                var fieldValue = normalized[field.Name];
                if (!string.IsNullOrWhiteSpace(field.ValidationRegex) && !Regex.IsMatch(fieldValue ?? string.Empty, field.ValidationRegex))
                    throw new InvalidOperationException($"Template field '{field.Name}' failed validation.");

                if ((field.Min.HasValue || field.Max.HasValue) && decimal.TryParse(fieldValue, out var number))
                {
                    if (field.Min.HasValue && number < field.Min.Value)
                        throw new InvalidOperationException($"Template field '{field.Name}' is below range.");
                    if (field.Max.HasValue && number > field.Max.Value)
                        throw new InvalidOperationException($"Template field '{field.Name}' is above range.");
                }
            }

            foreach (var rule in field.ValidationRules)
            {
                ValidateRule(rule, normalized);
            }
        }

        foreach (var rule in rules)
        {
            ValidateRule(rule, normalized);
        }
    }

    private static bool IsMissing(IDictionary<string, string?> values, string fieldName)
    {
        return !values.TryGetValue(fieldName, out var value) || string.IsNullOrWhiteSpace(value);
    }

    private static void ValidateRule(ClinicalValidationRuleDefinition rule, IDictionary<string, string?> values)
    {
        if (!string.IsNullOrWhiteSpace(rule.ConditionField) &&
            (!values.TryGetValue(rule.ConditionField, out var conditionValue) ||
             !string.Equals(conditionValue, rule.ConditionValue, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        var fieldName = rule.FieldName;
        values.TryGetValue(fieldName, out var value);
        var message = string.IsNullOrWhiteSpace(rule.Message)
            ? $"Template field '{fieldName}' failed {rule.RuleType} validation."
            : rule.Message;

        switch (rule.RuleType.Trim().ToLowerInvariant())
        {
            case "required":
                if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException(message);
                break;
            case "range":
                var parts = rule.Value.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (!decimal.TryParse(value, out var number)) throw new InvalidOperationException(message);
                if (parts.Length > 0 && decimal.TryParse(parts[0], out var min) && number < min) throw new InvalidOperationException(message);
                if (parts.Length > 1 && decimal.TryParse(parts[1], out var max) && number > max) throw new InvalidOperationException(message);
                break;
            case "regex":
                if (!Regex.IsMatch(value ?? string.Empty, rule.Value)) throw new InvalidOperationException(message);
                break;
            case "conditional":
                if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException(message);
                break;
            case "crossfield":
                if (!values.TryGetValue(rule.Parameter, out var other) || !string.Equals(value, other, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException(message);
                break;
            case "specialtyspecific":
                if (!string.IsNullOrWhiteSpace(rule.Value) && !string.Equals(value, rule.Value, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException(message);
                break;
        }
    }

    private static bool IsConditionSatisfied(string condition, IDictionary<string, string?> values)
    {
        var separator = condition.Contains("==", StringComparison.Ordinal) ? "==" : "=";
        var parts = condition.Split(separator, 2, StringSplitOptions.TrimEntries);
        return parts.Length != 2 || (values.TryGetValue(parts[0], out var value) && string.Equals(value, parts[1], StringComparison.OrdinalIgnoreCase));
    }

    private static string RenderTokens(string template, IDictionary<string, string?> values)
    {
        return Regex.Replace(template, "\\{\\{(?<name>[A-Za-z0-9_.-]+)\\}\\}", match =>
        {
            var name = match.Groups["name"].Value;
            return values.TryGetValue(name, out var value) ? value ?? string.Empty : string.Empty;
        });
    }

    private static IEnumerable<ClinicalTemplateField> ParseFieldDefinitions(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Array.Empty<ClinicalTemplateField>();

        try
        {
            var root = JsonDocument.Parse(value).RootElement;
            var fieldsElement = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("fields", out var nested)
                ? nested
                : root;
            if (fieldsElement.ValueKind == JsonValueKind.Array)
                return fieldsElement.EnumerateArray().Select(ParseField).Where(x => !string.IsNullOrWhiteSpace(x.Name)).ToList();
        }
        catch (JsonException)
        {
        }

        return ParseFieldList(value).Select(x => new ClinicalTemplateField { Name = x, Label = x });
    }

    private static IEnumerable<ClinicalWidgetDefinition> ParseWidgetDefinitions(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Array.Empty<ClinicalWidgetDefinition>();

        try
        {
            var root = JsonDocument.Parse(value).RootElement;
            if (root.ValueKind == JsonValueKind.Array)
            {
                return root.EnumerateArray().Select(ParseWidget).Where(x => !string.IsNullOrWhiteSpace(x.Name)).ToList();
            }
        }
        catch (JsonException)
        {
        }

        return ParseFieldList(value).Select(x => new ClinicalWidgetDefinition { Name = x, WidgetType = x });
    }

    private static ClinicalWidgetDefinition ParseWidget(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.String)
        {
            var name = element.GetString() ?? string.Empty;
            return new ClinicalWidgetDefinition { Name = name, WidgetType = name };
        }

        return new ClinicalWidgetDefinition
        {
            Name = element.TryGetProperty("name", out var widgetName) ? widgetName.GetString() ?? string.Empty : string.Empty,
            WidgetType = element.TryGetProperty("widgetType", out var widgetType) ? widgetType.GetString() ?? string.Empty : string.Empty,
            FieldName = element.TryGetProperty("fieldName", out var fieldName) ? fieldName.GetString() ?? string.Empty : string.Empty,
            Order = element.TryGetProperty("order", out var order) && order.TryGetInt32(out var orderValue) ? orderValue : 0,
            Settings = element.TryGetProperty("settings", out var settings) ? ParseStringDictionary(settings) : new Dictionary<string, string>()
        };
    }

    private static IEnumerable<ClinicalValidationRuleDefinition> ParseValidationRules(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Array.Empty<ClinicalValidationRuleDefinition>();

        try
        {
            var root = JsonDocument.Parse(value).RootElement;
            var rulesElement = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("rules", out var nested)
                ? nested
                : root;
            if (rulesElement.ValueKind == JsonValueKind.Array)
                return rulesElement.EnumerateArray().Select(ParseValidationRule).ToList();
        }
        catch (JsonException)
        {
        }

        return Array.Empty<ClinicalValidationRuleDefinition>();
    }

    private static ClinicalValidationRuleDefinition ParseValidationRule(JsonElement element)
    {
        return new ClinicalValidationRuleDefinition
        {
            FieldName = ReadString(element, "fieldName", "field"),
            RuleType = ReadString(element, "ruleType", "type"),
            Parameter = ReadString(element, "parameter", "otherField"),
            Value = ReadString(element, "value"),
            Message = ReadString(element, "message"),
            ConditionField = ReadString(element, "conditionField"),
            ConditionValue = ReadString(element, "conditionValue")
        };
    }

    private static IDictionary<string, string> ParseStringDictionary(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var root = JsonDocument.Parse(value).RootElement;
            return ParseStringDictionary(root);
        }
        catch (JsonException)
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private static IDictionary<string, string> ParseStringDictionary(JsonElement element)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (element.ValueKind != JsonValueKind.Object)
            return result;

        foreach (var property in element.EnumerateObject())
        {
            result[property.Name] = property.Value.ValueKind == JsonValueKind.String
                ? property.Value.GetString() ?? string.Empty
                : property.Value.GetRawText();
        }

        return result;
    }

    private static string ReadString(JsonElement element, params string[] names)
    {
        foreach (var name in names)
        {
            if (element.TryGetProperty(name, out var value))
                return value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : value.GetRawText();
        }

        return string.Empty;
    }

    private static bool IsMedicationMentioned(string prescription, string medication)
    {
        if (string.IsNullOrWhiteSpace(prescription) || string.IsNullOrWhiteSpace(medication))
            return false;

        return prescription.IndexOf(medication, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private class NoOpPreventiveFollowUpService : IPreventiveFollowUpService
    {
        public Task<IEnumerable<ClinicalAlert>> GeneratePreventiveFollowUpAlertsAsync(Guid patientId, Guid performedBy)
        {
            return Task.FromResult<IEnumerable<ClinicalAlert>>(Array.Empty<ClinicalAlert>());
        }

        public Task<IEnumerable<ClinicalAlert>> GetPendingFollowUpsAsync()
        {
            return Task.FromResult<IEnumerable<ClinicalAlert>>(Array.Empty<ClinicalAlert>());
        }
    }

    private class NoOpClinicalAlertService : IClinicalAlertService
    {
        public Task<ClinicalAlert> CreateAlertAsync(ClinicalAlert alert, Guid createdBy)
        {
            return Task.FromResult(alert);
        }

        public Task<IEnumerable<ClinicalAlert>> GetAlertsByPatientAsync(Guid patientId)
        {
            return Task.FromResult<IEnumerable<ClinicalAlert>>(Array.Empty<ClinicalAlert>());
        }

        public Task<IEnumerable<ClinicalAlert>> GetActiveAlertsAsync()
        {
            return Task.FromResult<IEnumerable<ClinicalAlert>>(Array.Empty<ClinicalAlert>());
        }

        public Task<ClinicalAlert?> GetAlertByIdAsync(Guid alertId)
        {
            return Task.FromResult<ClinicalAlert?>(null);
        }

        public Task MarkAlertViewedAsync(Guid alertId, Guid viewedBy)
        {
            return Task.CompletedTask;
        }

        public Task ResolveAlertAsync(Guid alertId, Guid resolvedBy)
        {
            return Task.CompletedTask;
        }

        public Task IgnoreAlertAsync(Guid alertId, Guid ignoredBy, string reason)
        {
            return Task.CompletedTask;
        }
    }

    private class NoOpClinicalRuleService : IClinicalRuleService
    {
        public Task<IEnumerable<ClinicalRule>> GetActiveRulesAsync()
        {
            return Task.FromResult<IEnumerable<ClinicalRule>>(Array.Empty<ClinicalRule>());
        }

        public Task<IEnumerable<ClinicalAlert>> EvaluateRulesAsync(Guid patientId, Guid performedBy)
        {
            return Task.FromResult<IEnumerable<ClinicalAlert>>(Array.Empty<ClinicalAlert>());
        }

        public Task<ClinicalRule> CreateRuleAsync(ClinicalRule rule)
        {
            return Task.FromResult(rule);
        }
    }

    private class NoOpPatientChartService : IPatientChartService
    {
        public Task<PatientChart> GetPatientChartAsync(Guid patientId)
        {
            return Task.FromResult(new PatientChart { Patient = null! });
        }

        public Task<PatientChart> BuildPatientChartAsync(Guid patientId)
        {
            return Task.FromResult(new PatientChart { Patient = null! });
        }
    }

    private static IEnumerable<string> ParseFieldList(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Array.Empty<string>();

        try
        {
            var json = JsonDocument.Parse(value);
            if (json.RootElement.ValueKind == JsonValueKind.Array)
            {
                var list = new List<string>();
                foreach (var element in json.RootElement.EnumerateArray())
                {
                    if (element.ValueKind == JsonValueKind.String)
                        list.Add(element.GetString() ?? string.Empty);
                }
                return list.Where(x => !string.IsNullOrWhiteSpace(x));
            }
        }
        catch (JsonException)
        {
            // Not JSON; fallback to comma-separated values.
        }

        return value.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim())
            .Where(x => !string.IsNullOrWhiteSpace(x));
    }

    private static bool HasEncounterValue(ClinicalEncounter encounter, string fieldName)
    {
        return fieldName.Trim().ToLowerInvariant() switch
        {
            "chiefcomplaint" => !string.IsNullOrWhiteSpace(encounter.ChiefComplaint),
            "historypresentillness" => !string.IsNullOrWhiteSpace(encounter.HistoryPresentIllness),
            "soapsubjective" => !string.IsNullOrWhiteSpace(encounter.SoapSubjective),
            "soapobjective" => !string.IsNullOrWhiteSpace(encounter.SoapObjective),
            "soapassessment" => !string.IsNullOrWhiteSpace(encounter.SoapAssessment),
            "soapplan" => !string.IsNullOrWhiteSpace(encounter.SoapPlan),
            "diagnoses" => encounter.Diagnoses.Any(),
            "prescriptions" => encounter.Prescriptions.Any(),
            "attachments" => encounter.Attachments.Any(),
            "notes" => encounter.ClinicalNotes.Any(),
            _ => false,
        };
    }

    private static IDictionary<string, string?> GetEncounterFieldValues(ClinicalEncounter encounter)
    {
        return new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["ChiefComplaint"] = encounter.ChiefComplaint,
            ["HistoryPresentIllness"] = encounter.HistoryPresentIllness,
            ["SoapSubjective"] = encounter.SoapSubjective,
            ["SoapObjective"] = encounter.SoapObjective,
            ["SoapAssessment"] = encounter.SoapAssessment,
            ["SoapPlan"] = encounter.SoapPlan,
            ["Diagnoses"] = encounter.Diagnoses.Any() ? string.Join(",", encounter.Diagnoses) : null,
            ["Prescriptions"] = encounter.Prescriptions.Any() ? string.Join(",", encounter.Prescriptions) : null,
            ["Attachments"] = encounter.Attachments.Any() ? string.Join(",", encounter.Attachments) : null,
            ["Notes"] = encounter.ClinicalNotes.Any() ? string.Join(",", encounter.ClinicalNotes) : null
        };
    }

    private static string GetTemplateExtensionType(Guid templateId)
    {
        return $"TEMPLATE:{templateId:N}";
    }

    private static void ValidateTemplateValues(ClinicalTemplateDefinition definition, IDictionary<string, string?> values)
    {
        if (definition == null) return;
        foreach (var section in definition.Sections)
        {
            foreach (var field in section.Fields)
            {
                if (field.Required && (!values.TryGetValue(field.Name, out var fieldValue) || string.IsNullOrWhiteSpace(fieldValue)))
                {
                    throw new InvalidOperationException($"Template field '{field.Name}' is required.");
                }

                if (!string.IsNullOrWhiteSpace(field.ValidationRegex) && values.TryGetValue(field.Name, out var value) && !string.IsNullOrWhiteSpace(value))
                {
                    if (!Regex.IsMatch(value, field.ValidationRegex))
                    {
                        throw new InvalidOperationException($"Template field '{field.Name}' failed validation.");
                    }
                }
            }
        }
    }

    private static ClinicalTemplateDefinition ParseTemplateDefinition(string definition)
    {
        if (string.IsNullOrWhiteSpace(definition))
        {
            return new ClinicalTemplateDefinition();
        }
        try
        {
            var element = JsonDocument.Parse(definition).RootElement;
            if (element.ValueKind == JsonValueKind.Object)
            {
                if (element.TryGetProperty("sections", out var sectionsElement) && sectionsElement.ValueKind == JsonValueKind.Array)
                {
                    return new ClinicalTemplateDefinition
                    {
                        TemplateType = element.TryGetProperty("templateType", out var sectionsTemplateType) ? sectionsTemplateType.GetString() ?? "SOAP" : "SOAP",
                        Layout = element.TryGetProperty("layout", out var sectionsLayout) ? sectionsLayout.GetString() ?? string.Empty : string.Empty,
                        Sections = sectionsElement.EnumerateArray().Select(ParseSection).ToList()
                    };
                }
                return new ClinicalTemplateDefinition
                {
                    TemplateType = element.TryGetProperty("templateType", out var singleTemplateType) ? singleTemplateType.GetString() ?? "SOAP" : "SOAP",
                    Layout = element.TryGetProperty("layout", out var singleLayout) ? singleLayout.GetString() ?? string.Empty : string.Empty,
                    Sections = new List<ClinicalTemplateSection>
                    {
                        new ClinicalTemplateSection
                        {
                            Title = element.GetProperty("title").GetString() ?? string.Empty,
                            Description = element.TryGetProperty("description", out var desc) ? desc.GetString() : null,
                            Fields = element.TryGetProperty("fields", out var fields) && fields.ValueKind == JsonValueKind.Array
                                ? fields.EnumerateArray().Select(ParseField).ToList()
                                : new List<ClinicalTemplateField>()
                        }
                    }
                };
            }
            if (element.ValueKind == JsonValueKind.Array)
            {
                return new ClinicalTemplateDefinition
                {
                    Sections = element.EnumerateArray().Select(ParseSection).ToList()
                };
            }
        }
        catch (JsonException)
        {
            // ignore invalid json and fallback to empty template
        }
        return new ClinicalTemplateDefinition();
    }

    private static ClinicalTemplateSection ParseSection(JsonElement element)
    {
        var section = new ClinicalTemplateSection
        {
            Title = element.TryGetProperty("title", out var title) ? title.GetString() ?? string.Empty : string.Empty,
            Description = element.TryGetProperty("description", out var desc) ? desc.GetString() : null,
            Layout = element.TryGetProperty("layout", out var layout) ? layout.GetString() ?? string.Empty : string.Empty,
            Order = element.TryGetProperty("order", out var order) && order.TryGetInt32(out var orderValue) ? orderValue : 0,
            Fields = element.TryGetProperty("fields", out var fields) && fields.ValueKind == JsonValueKind.Array
                ? fields.EnumerateArray().Select(ParseField).ToList()
                : new List<ClinicalTemplateField>()
        };
        return section;
    }

    private static ClinicalTemplateField ParseField(JsonElement fieldElement)
    {
        var field = new ClinicalTemplateField
        {
            Name = fieldElement.TryGetProperty("name", out var name) ? name.GetString() ?? string.Empty : string.Empty,
            Label = fieldElement.TryGetProperty("label", out var label) ? label.GetString() ?? string.Empty : string.Empty,
            Type = fieldElement.TryGetProperty("type", out var type) ? type.GetString() ?? "text" : "text",
            Widget = fieldElement.TryGetProperty("widget", out var widget) ? widget.GetString() ?? string.Empty : string.Empty,
            Layout = fieldElement.TryGetProperty("layout", out var layout) ? layout.GetString() ?? string.Empty : string.Empty,
            Order = fieldElement.TryGetProperty("order", out var order) && order.TryGetInt32(out var orderValue) ? orderValue : 0,
            Required = fieldElement.TryGetProperty("required", out var required) && required.GetBoolean(),
            ValidationRegex = fieldElement.TryGetProperty("validationRegex", out var regex) ? regex.GetString() : null,
            Condition = fieldElement.TryGetProperty("condition", out var condition) ? condition.GetString() : null,
            Unit = fieldElement.TryGetProperty("unit", out var unit) ? unit.GetString() : null,
            Min = fieldElement.TryGetProperty("min", out var min) && min.TryGetDecimal(out var minValue) ? minValue : null,
            Max = fieldElement.TryGetProperty("max", out var max) && max.TryGetDecimal(out var maxValue) ? maxValue : null,
            Options = fieldElement.TryGetProperty("options", out var options) && options.ValueKind == JsonValueKind.Array
                ? options.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString() ?? string.Empty).ToList()
                : new List<string>(),
            ValidationRules = fieldElement.TryGetProperty("validationRules", out var rules) && rules.ValueKind == JsonValueKind.Array
                ? rules.EnumerateArray().Select(ParseValidationRule).ToList()
                : new List<ClinicalValidationRuleDefinition>()
        };
        return field;
    }
}

