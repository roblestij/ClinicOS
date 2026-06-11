namespace OS.Application.Interfaces;

/// <summary>
/// Servicio de validación de licencia para comunicación LAN con servidor.
/// Implementa revalidación periódica, certificate pinning y bloqueo backend.
/// </summary>
public interface ILicenseValidationService
{
    /// <summary>
    /// Valida la licencia contra el servidor de licencias.
    /// </summary>
    /// <param name="serverUrl">URL del servidor de licencias (HTTPS obligatorio)</param>
    /// <param name="expectedThumbprint">Thumbprint esperado del certificado del servidor</param>
    /// <returns>true si la licencia es válida, false en caso contrario</returns>
    Task<bool> ValidateWithServerAsync(string serverUrl, string expectedThumbprint);

    /// <summary>
    /// Obtiene la fecha de la última validación exitosa.
    /// </summary>
    DateTime? LastValidServerCheck { get; }

    /// <summary>
    /// Verifica si la licencia necesita revalidación.
    /// </summary>
    /// <param name="revalidationIntervalHours">Intervalo de revalidación en horas (default: 24)</param>
    /// <returns>true si necesita revalidación</returns>
    bool NeedsRevalidation(int revalidationIntervalHours = 24);

    /// <summary>
    /// Fuerza una revalidación inmediata.
    /// </summary>
    Task ForceRevalidationAsync(string serverUrl, string expectedThumbprint);

    /// <summary>
    /// Obtiene el estado actual de la licencia.
    /// </summary>
    Domain.Enums.LicenseStatus GetCurrentStatus();

    /// <summary>
    /// Verifica si se puede realizar operaciones de escritura.
    /// </summary>
    /// <returns>true si se permite escritura</returns>
    bool CanWrite();

    /// <summary>
    /// Establece el estado de degradación (modo offline).
    /// </summary>
    void SetDegradedMode(bool isDegraded);
}
