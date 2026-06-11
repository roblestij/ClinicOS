using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using OS.Domain.Interfaces;
using ApplicationAuditService = OS.Application.Interfaces.IAuditService;

namespace OS.Infrastructure.Security;

/// <summary>
/// Servicio de anonimización irreversible de datos personales según HIPAA Safe Harbor y LFPDPPP Art.32.
/// Implementa técnicas de anonimización que previenen la re-identificación mientras preservan
/// la integridad referencial y el historial clínico legal (retención 5-6 años).
/// </summary>
public class AnonymizationService : IAnonymizationService
{
    private readonly IEncryptionService _encryptionService;
    private readonly ApplicationAuditService _auditService;

    public AnonymizationService(IEncryptionService encryptionService, ApplicationAuditService auditService)
    {
        _encryptionService = encryptionService ?? throw new ArgumentNullException(nameof(encryptionService));
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
    }

    /// <summary>
    /// Anonimiza datos demográficos PII de un paciente según HIPAA Safe Harbor.
    /// Preserva: expediente clínico, citas, facturación (requerido legalmente).
    /// Elimina irreversiblemente: nombre, email, teléfono, dirección, cédula, fecha de nacimiento exacta.
    /// </summary>
    /// <param name="patientData">Datos del paciente en formato JSON</param>
    /// <param name="anonymizedBy">ID del usuario que realizó la anonimización</param>
    /// <returns>Datos anonimizados en formato JSON</returns>
    public string AnonymizePatientData(string patientData, Guid anonymizedBy)
    {
        if (string.IsNullOrWhiteSpace(patientData))
            throw new ArgumentException("Los datos del paciente no pueden estar vacíos.", nameof(patientData));

        try
        {
            var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(patientData)
                ?? throw new InvalidOperationException("No se pudo deserializar los datos del paciente.");

            var anonymizedData = new Dictionary<string, object>();

            // Campos a anonimizar irreversiblemente (HIPAA Safe Harbor)
            var piiFields = new[] { "FirstName", "LastName", "Email", "Phone", "Address", "Cedula", "DateOfBirth" };

            foreach (var kvp in data)
            {
                if (piiFields.Contains(kvp.Key, StringComparer.OrdinalIgnoreCase))
                {
                    anonymizedData[kvp.Key] = AnonymizePiiField(kvp.Key, kvp.Value);
                }
                else
                {
                    // Preservar campos no-PII (expediente clínico, citas, etc.)
                    anonymizedData[kvp.Key] = kvp.Value;
                }
            }

            // Agregar metadatos de anonimización
            anonymizedData["AnonymizedAt"] = DateTime.UtcNow.ToString("O");
            anonymizedData["AnonymizedBy"] = anonymizedBy;
            anonymizedData["AnonymizationMethod"] = "HIPAA_Safe_Harbor_v1";
            anonymizedData["AnonymizationHash"] = ComputeAnonymizationHash(data);

            var result = JsonSerializer.Serialize(anonymizedData, new JsonSerializerOptions { WriteIndented = true });
            
            _auditService.LogInfoAsync("ANONYMIZATION", "PATIENT_DATA_ANONYMIZED", 
                $"Datos de paciente anonimizados por {anonymizedBy}", anonymizedBy).GetAwaiter().GetResult();

            return result;
        }
        catch (Exception ex)
        {
            _auditService.LogErrorAsync("ANONYMIZATION", "ANONYMIZATION_FAILED", 
                $"Error al anonimizar datos: {ex.Message}", null, ex).GetAwaiter().GetResult();
            throw;
        }
    }

    /// <summary>
    /// Anonimiza un campo PII específico según el tipo de dato.
    /// </summary>
    private object AnonymizePiiField(string fieldName, JsonElement value)
    {
        return fieldName.ToLowerInvariant() switch
        {
            "firstname" or "lastname" => AnonymizeName(value.GetString() ?? string.Empty),
            "email" => AnonymizeEmail(value.GetString() ?? string.Empty),
            "phone" => AnonymizePhone(value.GetString() ?? string.Empty),
            "address" => AnonymizeAddress(value.GetString() ?? string.Empty),
            "cedula" => AnonymizeIdentifier(value.GetString() ?? string.Empty),
            "dateofbirth" => AnonymizeDate(value.GetDateTime()),
            _ => "[ANONYMIZED]"
        };
    }

    /// <summary>
    /// Anonimiza nombres reemplazando con etiqueta genérica + hash irreversible.
    /// </summary>
    private string AnonymizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "[ANONYMIZED]";

        var hash = ComputeIrreversibleHash(name);
        return $"ANON-{hash[..8].ToUpperInvariant()}";
    }

    /// <summary>
    /// Anonimiza emails eliminando la parte local y conservando solo el dominio genérico.
    /// </summary>
    private string AnonymizeEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            return "[ANONYMIZED]";

        var hash = ComputeIrreversibleHash(email);
        return $"anon-{hash[..8].ToLowerInvariant()}@anonymized.local";
    }

    /// <summary>
    /// Anonimiza teléfonos reemplazando con formato genérico.
    /// </summary>
    private string AnonymizePhone(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return "[ANONYMIZED]";

        var hash = ComputeIrreversibleHash(phone);
        return "+XX-XXX-XXXX-{hash[..4].ToUpperInvariant()}";
    }

    /// <summary>
    /// Anonimiza direcciones reemplazando con etiqueta genérica + código postal anonimizado.
    /// </summary>
    private string AnonymizeAddress(string address)
    {
        if (string.IsNullOrWhiteSpace(address))
            return "[ANONYMIZED]";

        var hash = ComputeIrreversibleHash(address);
        return $"[ANONYMIZED_ADDRESS_{hash[..6].ToUpperInvariant()}]";
    }

    /// <summary>
    /// Anonimiza identificadores (cédula, SSN, etc.) reemplazando con formato genérico.
    /// </summary>
    private string AnonymizeIdentifier(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
            return "[ANONYMIZED]";

        var hash = ComputeIrreversibleHash(identifier);
        return $"XXXX-XXXX-XXXX-{hash[..4].ToUpperInvariant()}";
    }

    /// <summary>
    /// Anonimiza fechas de nacimiento reemplazando con año aproximado (rango de 5 años).
    /// HIPAA Safe Harbor permite: año, edad >90, o rangos >5 años.
    /// </summary>
    private string AnonymizeDate(DateTime dateOfBirth)
    {
        // Reducir precisión al año + rango de 5 años para cumplir HIPAA Safe Harbor
        var year = dateOfBirth.Year;
        var yearRange = (year / 5) * 5; // Redondear al múltiplo de 5 más cercano
        return $"{yearRange}-{yearRange + 4}";
    }

    /// <summary>
    /// Calcula un hash irreversible usando SHA-256 del dato original + salt aleatorio por operación.
    /// Este hash NO puede revertirse al dato original.
    /// </summary>
    private string ComputeIrreversibleHash(string input)
    {
        var salt = Guid.NewGuid().ToString("N");
        var combined = $"{input}|{salt}|AnonV1";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(combined));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// Calcula un hash de integridad de los datos originales para auditoría.
    /// Permite verificar que los datos no fueron modificados antes de la anonimización.
    /// </summary>
    private string ComputeAnonymizationHash(Dictionary<string, JsonElement> originalData)
    {
        var sortedKeys = originalData.Keys.OrderBy(k => k).ToArray();
        var combined = string.Join("|", sortedKeys.Select(k => originalData[k].ToString()));
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(combined));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// Verifica si los datos ya están anonimizados (para evitar doble anonimización).
    /// </summary>
    public bool IsDataAnonymized(string data)
    {
        if (string.IsNullOrWhiteSpace(data))
            return false;

        try
        {
            var parsed = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(data);
            if (parsed == null)
                return false;

            return parsed.ContainsKey("AnonymizedAt") && 
                   parsed.ContainsKey("AnonymizationMethod");
        }
        catch
        {
            return false;
        }
    }
}
