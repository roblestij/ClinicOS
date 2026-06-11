using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Preferencias de usuario.
/// Almacena configuraciones personalizadas del usuario.
/// </summary>
public class UserPreferences : AggregateRoot
{
    /// <summary>
    /// ID del usuario.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Indica si la visita guiada está desactivada.
    /// </summary>
    public bool TourDisabled { get; set; }

    /// <summary>
    /// Idioma preferido (ES, EN).
    /// </summary>
    public string PreferredLanguage { get; set; } = "ES";

    /// <summary>
    /// Tema preferido (LIGHT, DARK).
    /// </summary>
    public string PreferredTheme { get; set; } = "LIGHT";

    /// <summary>
    /// Notificaciones habilitadas.
    /// </summary>
    public bool NotificationsEnabled { get; set; } = true;

    /// <summary>
    /// Sonidos habilitados.
    /// </summary>
    public bool SoundsEnabled { get; set; } = true;

    /// <summary>
    /// Usuario asociado (navegación).
    /// </summary>
    public User? User { get; set; }

    /// <summary>
    /// Desactiva la visita guiada.
    /// </summary>
    public void DisableTour()
    {
        TourDisabled = true;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Activa la visita guiada.
    /// </summary>
    public void EnableTour()
    {
        TourDisabled = false;
        UpdatedAt = DateTime.UtcNow;
    }
}
