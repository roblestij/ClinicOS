using System.Text.Json.Serialization;

namespace OS.Infrastructure.Security;

/// <summary>
/// Modelo para el payload JSON en archivos de licencia (.key y .renew).
/// </summary>
public sealed class LicenseFilePayload
{
    [JsonPropertyName("licenseId")]
    public string LicenseId { get; set; } = string.Empty;

    [JsonPropertyName("hwidAdmin")]
    public string HwidAdmin { get; set; } = string.Empty;

    [JsonPropertyName("deploymentMode")]
    public string DeploymentMode { get; set; } = "Standalone"; // Standalone, Network, Cloud

    [JsonPropertyName("maxEquipment")]
    public int MaxEquipment { get; set; } = 1;

    [JsonPropertyName("expiryDate")]
    public DateTime ExpiryDate { get; set; }

    [JsonPropertyName("graceDate")]
    public DateTime GraceDate { get; set; }

    [JsonPropertyName("isRenewal")]
    public bool IsRenewal { get; set; } = false;

    [JsonPropertyName("features")]
    public Dictionary<string, bool> Features { get; set; } = new();

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [JsonPropertyName("issuedBy")]
    public string IssuedBy { get; set; } = "ClinicOS_LicenseEngine";
}

/// <summary>
/// Contenedor para archivo de licencia con datos y firma.
/// </summary>
public sealed class LicenseFileContainer
{
    public LicenseFilePayload Payload { get; set; } = new();
    public string PayloadJson { get; set; } = string.Empty;
    public string SignatureHex { get; set; } = string.Empty;
    public string FileType { get; set; } = "key"; // "key" o "renew"
    public DateTime LoadedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Estado actual de la licencia para almacenamiento cifrado.
/// </summary>
public sealed class LicenseStateSnapshot
{
    public string LicenseId { get; set; } = string.Empty;
    public string HwidAdmin { get; set; } = string.Empty;
    public string DeploymentMode { get; set; } = "Standalone";
    public int MaxEquipment { get; set; } = 1;
    public DateTime ExpiryDate { get; set; }
    public DateTime GraceDate { get; set; }
    public Dictionary<string, bool> Features { get; set; } = new();
    public DateTime LastValidated { get; set; } = DateTime.UtcNow;
    public bool IsLocked { get; set; } = false;
    public string StateSignatureHex { get; set; } = string.Empty; // Firma del estado
}
