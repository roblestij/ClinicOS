namespace OS.Domain.Interfaces;

/// <summary>
/// Interfaz para el servicio de anonimización de datos personales.
/// Implementa técnicas de anonimización según HIPAA Safe Harbor y LFPDPPP Art.32.
/// </summary>
public interface IAnonymizationService
{
    /// <summary>
    /// Anonimiza datos demográficos PII de un paciente según HIPAA Safe Harbor.
    /// Preserva: expediente clínico, citas, facturación (requerido legalmente).
    /// Elimina irreversiblemente: nombre, email, teléfono, dirección, cédula, fecha de nacimiento exacta.
    /// </summary>
    /// <param name="patientData">Datos del paciente en formato JSON</param>
    /// <param name="anonymizedBy">ID del usuario que realizó la anonimización</param>
    /// <returns>Datos anonimizados en formato JSON</returns>
    string AnonymizePatientData(string patientData, Guid anonymizedBy);

    /// <summary>
    /// Verifica si los datos ya están anonimizados (para evitar doble anonimización).
    /// </summary>
    /// <param name="data">Datos a verificar</param>
    /// <returns>True si los datos están anonimizados</returns>
    bool IsDataAnonymized(string data);
}
