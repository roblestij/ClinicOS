using OS.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace OS.Application.Interfaces
{
	public interface IClinicalEncounterService
	{
		Task<ClinicalEncounter> CreateAsync(ClinicalEncounter encounter);
		Task<ClinicalEncounter?> GetByIdAsync(Guid id);
		Task<IEnumerable<ClinicalEncounter>> GetByPatientAsync(Guid patientId);

		// Behavioral operations
		Task OpenAsync(Guid encounterId, Guid performedBy);
		Task CloseAsync(Guid encounterId, Guid performedBy);
		Task AddDiagnosisAsync(Guid encounterId, string diagnosis, Guid performedBy);
		Task RemoveDiagnosisAsync(Guid encounterId, string diagnosis, Guid performedBy);
		Task AddPrescriptionAsync(Guid encounterId, string prescription, Guid performedBy);
		Task<IEnumerable<string>> ValidatePrescriptionAsync(Guid encounterId, string prescription);
		Task RemovePrescriptionAsync(Guid encounterId, string prescription, Guid performedBy);
		Task AttachDocumentAsync(Guid encounterId, string documentReference, Guid performedBy);
		Task DetachDocumentAsync(Guid encounterId, string documentReference, Guid performedBy);
		Task AddClinicalNoteAsync(Guid encounterId, string note, Guid performedBy);
		Task UpdateSoapAsync(Guid encounterId, string subjective, string objective, string assessment, string plan, Guid performedBy);
		Task SignAsync(Guid encounterId, Guid signerUserId);
		Task InvalidateSignatureAsync(Guid encounterId, Guid performedBy);
        Task<IEnumerable<EncounterExtension>> GetExtensionsAsync(Guid encounterId);
        Task AddExtensionAsync(Guid encounterId, EncounterExtension extension);
		Task<ClinicalTemplateDefinition> GetTemplateDefinitionAsync(Guid templateId);
		Task<IDictionary<string, string?>> GetTemplateValuesAsync(Guid encounterId, Guid templateId);
		Task ApplyTemplateValuesAsync(Guid encounterId, Guid templateId, IDictionary<string, string?> values);
        Task<SpecialtyRuntimeDefinition> GetSpecialtyRuntimeDefinitionAsync(Guid encounterId);
        Task<IDictionary<string, string?>> GetSpecialtyFieldValuesAsync(Guid encounterId);
        Task ApplySpecialtyFieldValuesAsync(Guid encounterId, IDictionary<string, string?> values);
        Task ValidateSpecialtyFieldValuesAsync(Guid encounterId, IDictionary<string, string?> values);
        Task<string> RenderPrintTemplateAsync(Guid encounterId, string templateType);
        Task ValidateAgainstSpecialtyProfileAsync(Guid encounterId);    }
}
