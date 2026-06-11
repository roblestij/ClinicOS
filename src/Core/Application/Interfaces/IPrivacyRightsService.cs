using OS.Domain.Entities;

namespace OS.Application.Interfaces;

public interface IPrivacyRightsService
{
    /// <summary>Registra el consentimiento del titular (LFPDPPP / HIPAA).</summary>
    Task<ConsentRecord> RecordConsentAsync(Guid subjectId, string subjectType, Guid? acceptedByUserId);

    /// <summary>Abre una solicitud ARCO/HIPAA Right of Access.</summary>
    Task<ArcoRequest> OpenArcoRequestAsync(Guid patientId, ArcoRequestType requestType);

    /// <summary>Resuelve una solicitud ARCO con notas de resolucion.</summary>
    Task ResolveArcoRequestAsync(Guid requestId, string resolutionNotes);

    /// <summary>Derecho de ACCESO: exporta todos los datos del paciente en JSON.</summary>
    Task<string> ExportPatientDataAsync(Guid patientId, string exportedByUserId);

    /// <summary>Derecho de RECTIFICACION: actualiza datos demograficos del paciente con auditoria.</summary>
    Task RectifyPatientDataAsync(Guid patientId, string fieldName, string newValue, string rectifiedByUserId);

    /// <summary>Derecho de CANCELACION: anonimiza datos del paciente preservando integridad referencial e historial clinico legal.</summary>
    Task AnonymizePatientDataAsync(Guid patientId, string reason, string anonymizedByUserId);

    /// <summary>Derecho de OPOSICION: registra oposicion del paciente al uso de sus datos para finalidades especificas.</summary>
    Task RecordOppositionAsync(Guid patientId, string purpose, string reason, Guid? opposedByUserId);
}
