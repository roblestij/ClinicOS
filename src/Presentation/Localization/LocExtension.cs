using System.Windows.Markup;
using Microsoft.Extensions.DependencyInjection;

namespace OS.Presentation.Localization;

[MarkupExtensionReturnType(typeof(string))]
public sealed class LocExtension : MarkupExtension
{
    public string Key { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (string.IsNullOrWhiteSpace(Key))
            return string.Empty;

        var loc = App.ServiceProvider?.GetService<ILocalizationService>();
        return loc?.GetString(Key) ?? Key;
    }
}
