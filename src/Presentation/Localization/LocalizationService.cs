using System.Globalization;
using System.Resources;

namespace OS.Presentation.Localization;

public sealed class LocalizationService : ILocalizationService
{
    private readonly ResourceManager _resources;
    private CultureInfo _culture;

    public LocalizationService()
    {
        _resources = new ResourceManager("OS.Presentation.Localization.Strings", typeof(LocalizationService).Assembly);
#if LANG_EN
        _culture = CultureInfo.GetCultureInfo("en-US");
#else
        _culture = CultureInfo.GetCultureInfo("es-MX");
#endif
    }

    public string CurrentCulture => _culture.Name;

    public string GetString(string key)
    {
        var value = _resources.GetString(key, _culture);
        return string.IsNullOrEmpty(value) ? key : value;
    }

    public void SetCulture(string culture)
    {
        _culture = CultureInfo.GetCultureInfo(culture);
        CultureInfo.DefaultThreadCurrentCulture = _culture;
        CultureInfo.DefaultThreadCurrentUICulture = _culture;
    }
}
