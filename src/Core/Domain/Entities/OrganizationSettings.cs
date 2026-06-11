using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Configuración operativa de la organización.
/// Permite almacenar información comercial, legal y operativa sin implementar multitenancy.
/// </summary>
public class OrganizationSettings : AggregateRoot
{
    /// <summary>
    /// Nombre comercial de la organización.
    /// </summary>
    public string CommercialName { get; set; } = string.Empty;

    /// <summary>
    /// Razón social (nombre legal).
    /// </summary>
    public string LegalName { get; set; } = string.Empty;

    /// <summary>
    /// RFC / Tax ID.
    /// </summary>
    public string TaxId { get; set; } = string.Empty;

    /// <summary>
    /// Dirección física.
    /// </summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>
    /// Teléfono de contacto.
    /// </summary>
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// Correo electrónico de contacto.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Logo de la organización (URL o base64).
    /// </summary>
    public string? Logo { get; set; }

    /// <summary>
    /// Idioma por defecto (es, en).
    /// </summary>
    public string DefaultLanguage { get; set; } = "es";

    /// <summary>
    /// Zona horaria (IANA format, e.g., "America/Mexico_City").
    /// </summary>
    public string TimeZone { get; set; } = "America/Mexico_City";

    /// <summary>
    /// Referencia al registro de administrador.
    /// </summary>
    public Guid? AdminRegistrationId { get; set; }

    /// <summary>
    /// Registro de administrador asociado.
    /// </summary>
    public AdminRegistration? AdminRegistration { get; set; }
}
