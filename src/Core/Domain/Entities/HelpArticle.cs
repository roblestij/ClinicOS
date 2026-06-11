using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Artículo de ayuda.
/// Contiene documentación y guías para usuarios.
/// </summary>
public class HelpArticle : AggregateRoot
{
    /// <summary>
    /// Título del artículo.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Contenido del artículo (formato Markdown).
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Categoría (GETTING_STARTED, MODULES, REPORTS, SETTINGS, TROUBLESHOOTING).
    /// </summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Etiquetas para búsqueda.
    /// </summary>
    public string Tags { get; set; } = string.Empty;

    /// <summary>
    /// Orden de visualización.
    /// </summary>
    public int DisplayOrder { get; set; }

    /// <summary>
    /// Indica si está publicado.
    /// </summary>
    public bool IsPublished { get; set; }

    /// <summary>
    /// Número de vistas.
    /// </summary>
    public int ViewCount { get; set; }

    /// <summary>
    /// Indica si es artículo destacado.
    /// </summary>
    public bool IsFeatured { get; set; }

    /// <summary>
    /// Preguntas frecuentes asociadas.
    /// </summary>
    public ICollection<FAQ> FAQs { get; } = new List<FAQ>();

    /// <summary>
    /// Incrementa el contador de vistas.
    /// </summary>
    public void IncrementViewCount()
    {
        ViewCount++;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Publica el artículo.
    /// </summary>
    public void Publish()
    {
        IsPublished = true;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Despublica el artículo.
    /// </summary>
    public void Unpublish()
    {
        IsPublished = false;
        UpdatedAt = DateTime.UtcNow;
    }
}
