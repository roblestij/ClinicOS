using System;
using System.Collections.Generic;
using System.Linq;
using Serilog;

namespace OS.Presentation.Localization;

/// <summary>
/// Interfaz para gestión de idiomas (inyectable en servicios y ViewModels).
/// </summary>
public interface ILocaleService
{
    /// <summary>
    /// Idioma actual (en, es, fr, etc).
    /// </summary>
    string CurrentLanguage { get; set; }

    /// <summary>
    /// Obtiene una traducción por clave.
    /// </summary>
    string GetTranslation(string key);

    /// <summary>
    /// Lista de idiomas disponibles.
    /// </summary>
    IEnumerable<string> AvailableLanguages { get; }

    /// <summary>
    /// Evento cuando cambia el idioma.
    /// </summary>
    event EventHandler? LanguageChanged;
}

/// <summary>
/// Implementación de ILocaleService basada en LocaleManager singleton.
/// </summary>
public sealed class LocaleService : ILocaleService
{
    private readonly ILogger _logger;

    public event EventHandler? LanguageChanged;

    public LocaleService()
    {
        _logger = Log.ForContext<LocaleService>();
        LocaleManager.Instance.PropertyChanged += (sender, e) =>
        {
            if (e.PropertyName == nameof(LocaleManager.CurrentLanguage))
            {
                LanguageChanged?.Invoke(this, EventArgs.Empty);
                _logger.Debug("Evento LanguageChanged disparado");
            }
        };
    }

    public string CurrentLanguage
    {
        get => LocaleManager.Instance.CurrentLanguage;
        set => LocaleManager.Instance.CurrentLanguage = value;
    }

    public string GetTranslation(string key) => LocaleManager.Instance.GetTranslation(key);

    public IEnumerable<string> AvailableLanguages => LocaleManager.Instance.GetAvailableLanguages();
}
