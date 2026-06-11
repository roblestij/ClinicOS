using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Serilog;

namespace OS.Presentation.Localization;

/// <summary>
/// Gestor de localización con carga dinámica de JSON desde /Languages.
/// Implementa INotifyPropertyChanged para hot-swapping de idiomas sin reinicio.
/// Singleton Observable.
/// </summary>
public sealed class LocaleManager : INotifyPropertyChanged, IDisposable
{
    private static LocaleManager? _instance;
    private static readonly object _lockObject = new object();

    private readonly Dictionary<string, Dictionary<string, string>> _translations = new();
    private readonly ILogger _logger;
    private readonly string _languagesPath;
    private readonly JsonSerializerOptions _jsonOptions;
    
    private string _currentLanguage = "en";
    private FileSystemWatcher? _fileWatcher;
    private bool _isDisposed = false;

    public string CurrentLanguage
    {
        get => _currentLanguage;
        set
        {
            if (_currentLanguage != value && _translations.ContainsKey(value))
            {
                _currentLanguage = value;
                CultureInfo.DefaultThreadCurrentCulture = new CultureInfo(GetCultureCode(value));
                CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo(GetCultureCode(value));
                OnPropertyChanged();
                _logger.Information("Idioma cambiado a: {Language}", value);
            }
        }
    }

    /// <summary>
    /// Singleton factory con thread-safe initialization.
    /// </summary>
    public static LocaleManager Instance
    {
        get
        {
            if (_instance == null)
            {
                lock (_lockObject)
                {
                    if (_instance == null)
                    {
                        _instance = new LocaleManager();
                    }
                }
            }
            return _instance;
        }
    }

    private LocaleManager()
    {
        _logger = Log.ForContext<LocaleManager>();
        
        // Calcular ruta de /Languages relativa al ejecutable
        _languagesPath = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "Languages"
        );

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        // Inicializar traducciones desde disco
        InitializeTranslations();

        // Configurar watcher para cambios en archivos
        SetupFileWatcher();

        _logger.Information("LocaleManager inicializado en: {Path}", _languagesPath);
    }

    /// <summary>
    /// Carga todos los archivos JSON de idiomas desde /Languages.
    /// </summary>
    private void InitializeTranslations()
    {
        try
        {
            if (!Directory.Exists(_languagesPath))
            {
                _logger.Warning("Carpeta /Languages no encontrada. Creando estructura...");
                Directory.CreateDirectory(_languagesPath);
                CreateDefaultLanguageFiles();
                return;
            }

            // Buscar archivos *.json (ej: en.json, es.json, fr.json)
            var languageFiles = Directory.GetFiles(_languagesPath, "*.json", SearchOption.TopDirectoryOnly);

            if (languageFiles.Length == 0)
            {
                _logger.Warning("No se encontraron archivos de idioma en {Path}", _languagesPath);
                CreateDefaultLanguageFiles();
                return;
            }

            foreach (var filePath in languageFiles)
            {
                try
                {
                    var languageCode = Path.GetFileNameWithoutExtension(filePath);
                    var jsonContent = File.ReadAllText(filePath);
                    var translations = JsonSerializer.Deserialize<Dictionary<string, string>>(jsonContent, _jsonOptions);

                    if (translations != null)
                    {
                        _translations[languageCode] = translations;
                        _logger.Information("Idioma cargado: {Language} ({Count} claves)", languageCode, translations.Count);
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Error al cargar archivo de idioma: {File}", filePath);
                }
            }

            // Asegurar que existe al menos 'en'
            if (!_translations.ContainsKey("en"))
            {
                _logger.Warning("Idioma 'en' no encontrado. Usando como idioma por defecto.");
                _translations["en"] = new Dictionary<string, string>();
            }

            _currentLanguage = _translations.Keys.FirstOrDefault() ?? "en";
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error fatale al inicializar traducciones");
        }
    }

    /// <summary>
    /// Crea archivos de idioma por defecto si no existen.
    /// </summary>
    private void CreateDefaultLanguageFiles()
    {
        try
        {
            Directory.CreateDirectory(_languagesPath);

            // Crear en.json por defecto
            var enJson = new Dictionary<string, string>
            {
                { "App.Title", "ClinicOS - Clinical Management System" },
                { "App.Version", "1.0.0" },
                { "Common.Ok", "OK" },
                { "Common.Cancel", "Cancel" },
                { "Common.Save", "Save" },
                { "Common.Delete", "Delete" },
                { "Common.Edit", "Edit" },
                { "Common.Close", "Close" },
                { "Common.Confirm", "Confirm" },
                { "Auth.Login", "Login" },
                { "Auth.Logout", "Logout" },
                { "Auth.Username", "Username" },
                { "Auth.Password", "Password" }
            };

            var enPath = Path.Combine(_languagesPath, "en.json");
            File.WriteAllText(enPath, JsonSerializer.Serialize(enJson, new JsonSerializerOptions { WriteIndented = true }));
            _logger.Information("Archivo en.json creado por defecto");

            // Crear es.json por defecto
            var esJson = new Dictionary<string, string>
            {
                { "App.Title", "ClinicOS - Sistema de Gestión Clínica" },
                { "App.Version", "1.0.0" },
                { "Common.Ok", "Aceptar" },
                { "Common.Cancel", "Cancelar" },
                { "Common.Save", "Guardar" },
                { "Common.Delete", "Eliminar" },
                { "Common.Edit", "Editar" },
                { "Common.Close", "Cerrar" },
                { "Common.Confirm", "Confirmar" },
                { "Auth.Login", "Iniciar Sesión" },
                { "Auth.Logout", "Cerrar Sesión" },
                { "Auth.Username", "Usuario" },
                { "Auth.Password", "Contraseña" }
            };

            var esPath = Path.Combine(_languagesPath, "es.json");
            File.WriteAllText(esPath, JsonSerializer.Serialize(esJson, new JsonSerializerOptions { WriteIndented = true }));
            _logger.Information("Archivo es.json creado por defecto");

            // Recargar traducciones
            InitializeTranslations();
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error al crear archivos de idioma por defecto");
        }
    }

    /// <summary>
    /// Configura un watcher para detectar cambios en archivos de idioma.
    /// </summary>
    private void SetupFileWatcher()
    {
        try
        {
            _fileWatcher = new FileSystemWatcher(_languagesPath)
            {
                Filter = "*.json",
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size
            };

            _fileWatcher.Changed += (sender, e) =>
            {
                _logger.Information("Archivo de idioma modificado: {File}. Recargando...", e.Name);
                Task.Delay(500).ContinueWith(_ => ReloadLanguageFile(e.Name)); // Delay para evitar acceso exclusivo
            };

            _fileWatcher.EnableRaisingEvents = true;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error al configurar file watcher para idiomas");
        }
    }

    /// <summary>
    /// Recarga un archivo de idioma específico.
    /// </summary>
    private void ReloadLanguageFile(string fileName)
    {
        try
        {
            var languageCode = Path.GetFileNameWithoutExtension(fileName);
            var filePath = Path.Combine(_languagesPath, fileName);

            if (!File.Exists(filePath))
                return;

            var jsonContent = File.ReadAllText(filePath);
            var translations = JsonSerializer.Deserialize<Dictionary<string, string>>(jsonContent, _jsonOptions);

            if (translations != null)
            {
                _translations[languageCode] = translations;
                OnPropertyChanged(nameof(CurrentLanguage)); // Notificar cambios a bindings
                _logger.Information("Idioma recargado: {Language}", languageCode);
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error al recargar archivo de idioma: {File}", fileName);
        }
    }

    /// <summary>
    /// Obtiene una traducción por clave, devolviendo la clave si no existe.
    /// </summary>
    public string GetTranslation(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return string.Empty;

        if (_translations.TryGetValue(_currentLanguage, out var languageDict) &&
            languageDict.TryGetValue(key, out var value))
        {
            return value;
        }

        // Fallback a inglés si el idioma actual no tiene la clave
        if (_translations.TryGetValue("en", out var enDict) &&
            enDict.TryGetValue(key, out var enValue))
        {
            _logger.Warning("Clave '{Key}' no encontrada en {Language}. Usando versión en inglés.", key, _currentLanguage);
            return enValue;
        }

        // Clave no encontrada en ningún idioma
        _logger.Warning("Clave de traducción '{Key}' no encontrada en ningún idioma", key);
        return key;
    }

    /// <summary>
    /// Obtiene la lista de idiomas disponibles.
    /// </summary>
    public IEnumerable<string> GetAvailableLanguages() => _translations.Keys.OrderBy(k => k);

    /// <summary>
    /// Convierte código de idioma a CultureInfo (ej: "es" -> "es-MX", "en" -> "en-US").
    /// </summary>
    private string GetCultureCode(string languageCode) => languageCode switch
    {
        "es" => "es-MX",
        "en" => "en-US",
        "fr" => "fr-FR",
        "de" => "de-DE",
        "pt" => "pt-BR",
        _ => "en-US"
    };

    /// <summary>
    /// INotifyPropertyChanged implementation para hot-swapping.
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public void Dispose()
    {
        if (_isDisposed) return;

        _fileWatcher?.Dispose();
        _isDisposed = true;
    }
}
