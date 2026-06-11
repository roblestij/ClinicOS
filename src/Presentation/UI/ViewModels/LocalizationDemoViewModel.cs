using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using OS.Presentation.Localization;
using Serilog;

namespace OS.Presentation.UI.ViewModels;

/// <summary>
/// ViewModel de ejemplo para demostrar el uso del sistema de localización.
/// Permite cambiar el idioma dinámicamente con actualización automática de todas las vistas.
/// </summary>
public partial class LocalizationDemoViewModel : INotifyPropertyChanged
{
    private readonly ILocaleService _localeService;
    private readonly ILogger _logger;
    private string _selectedLanguage = "en";

    public LocalizationDemoViewModel(ILocaleService localeService)
    {
        _localeService = localeService;
        _logger = Log.ForContext<LocalizationDemoViewModel>();

        // Suscribirse a cambios de idioma
        _localeService.LanguageChanged += (sender, e) =>
        {
            _logger.Information("Idioma cambió a: {Language}", _localeService.CurrentLanguage);
            OnPropertyChanged(nameof(TranslatedTitle));
            OnPropertyChanged(nameof(TranslatedWelcome));
        };

        // Cargar idioma actual
        _selectedLanguage = _localeService.CurrentLanguage;
    }

    /// <summary>
    /// Lista de idiomas disponibles.
    /// </summary>
    public IEnumerable<string> AvailableLanguages => _localeService.AvailableLanguages;

    /// <summary>
    /// Idioma seleccionado actualmente.
    /// </summary>
    public string SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (_selectedLanguage != value && _localeService.AvailableLanguages.Contains(value))
            {
                _selectedLanguage = value;
                _localeService.CurrentLanguage = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Ejemplos de propiedades traducidas que se actualizan automáticamente.
    /// </summary>
    public string TranslatedTitle => _localeService.GetTranslation("App.Title");
    public string TranslatedWelcome => _localeService.GetTranslation("Dashboard.Welcome");
    public string TranslatedDashboard => _localeService.GetTranslation("Dashboard.Title");
    public string TranslatedPatients => _localeService.GetTranslation("Patients.Title");
    public string TranslatedAppointments => _localeService.GetTranslation("Appointments.Title");
    public string TranslatedSettings => _localeService.GetTranslation("Settings.Title");

    /// <summary>
    /// Comando para cambiar el idioma.
    /// </summary>
    [RelayCommand]
    public void ChangeLanguage(string language)
    {
        SelectedLanguage = language;
        _logger.Information("Idioma cambiado por comando: {Language}", language);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
