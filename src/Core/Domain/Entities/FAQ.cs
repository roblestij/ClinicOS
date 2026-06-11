using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Pregunta Frecuente (FAQ).
/// Preguntas y respuestas comunes sobre el sistema.
/// </summary>
public class FAQ : AggregateRoot
{
    /// <summary>
    /// Pregunta.
    /// </summary>
    public string Question { get; set; } = string.Empty;

    /// <summary>
    /// Respuesta.
    /// </summary>
    public string Answer { get; set; } = string.Empty;

    /// <summary>
    /// Categoría (GENERAL, MODULES, LICENSING, TECHNICAL).
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Orden de visualización.
    /// </summary>
    public int DisplayOrder { get; set; }

    /// <summary>
    /// Indica si está activo.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Número de vistas.
    /// </summary>
    public int ViewCount { get; set; }

    /// <summary>
    /// ID del artículo de ayuda relacionado (opcional).
    /// </summary>
    public Guid? HelpArticleId { get; set; }

    /// <summary>
    /// Artículo de ayuda relacionado (navegación).
    /// </summary>
    public HelpArticle? HelpArticle { get; set; }

    /// <summary>
    /// Incrementa el contador de vistas.
    /// </summary>
    public void IncrementViewCount()
    {
        ViewCount++;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Activa la FAQ.
    /// </summary>
    public void Activate()
    {
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Desactiva la FAQ.
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }
}
