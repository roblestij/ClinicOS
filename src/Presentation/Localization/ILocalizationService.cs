namespace OS.Presentation.Localization;

public interface ILocalizationService
{
    string CurrentCulture { get; }
    string GetString(string key);
    void SetCulture(string culture);
}
