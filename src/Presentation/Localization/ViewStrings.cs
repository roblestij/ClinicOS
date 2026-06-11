using Microsoft.Extensions.DependencyInjection;

namespace OS.Presentation.Localization;

public static class ViewStrings
{
    public static string Get(string key) =>
        App.ServiceProvider.GetRequiredService<ILocalizationService>().GetString(key);
}
