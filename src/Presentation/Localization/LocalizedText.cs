using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;

namespace OS.Presentation.Localization;

public static class LocalizedText
{
    public static readonly DependencyProperty KeyProperty =
        DependencyProperty.RegisterAttached(
            "Key",
            typeof(string),
            typeof(LocalizedText),
            new PropertyMetadata(null, OnKeyChanged));

    public static void SetKey(DependencyObject element, string value) => element.SetValue(KeyProperty, value);
    public static string? GetKey(DependencyObject element) => (string?)element.GetValue(KeyProperty);

    private static void OnKeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is not string key || string.IsNullOrWhiteSpace(key))
            return;

        Apply(d, Resolve(key));
    }

    public static string Resolve(string key)
    {
        var loc = App.ServiceProvider?.GetService<ILocalizationService>();
        return loc?.GetString(key) ?? key;
    }

    public static void Apply(DependencyObject d, string text)
    {
        switch (d)
        {
            case TextBlock tb:
                tb.Text = text;
                break;
            case Button btn:
                btn.Content = text;
                break;
            case CheckBox cb:
                cb.Content = text;
                break;
            case Page page:
                page.Title = text;
                break;
            case Window window:
                window.Title = text;
                break;
            case HeaderedContentControl headered:
                headered.Header = text;
                break;
            case ContentControl cc:
                cc.Content = text;
                break;
        }
    }

    public static void ApplyTree(DependencyObject root)
    {
        if (GetKey(root) is { Length: > 0 } rootKey)
            Apply(root, Resolve(rootKey));
        else if (root is FrameworkElement { Tag: string tagKey } && IsResourceKey(tagKey))
            Apply(root, Resolve(tagKey));

        if (root is not FrameworkElement fe)
            return;

        var count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(fe);
        for (var i = 0; i < count; i++)
        {
            if (System.Windows.Media.VisualTreeHelper.GetChild(fe, i) is DependencyObject child)
                ApplyTree(child);
        }
    }

    private static bool IsResourceKey(string value) =>
        value.Contains('_') && !value.Contains(' ');
}
