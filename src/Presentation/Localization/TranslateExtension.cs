using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;

namespace OS.Presentation.Localization;

/// <summary>
/// MarkupExtension para XAML: {local:Translate Key="..."} 
/// Soporta hot-swapping de idiomas con actualización automática de bindings.
/// </summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class TranslateExtension : MarkupExtension
{
    private string _key = string.Empty;
    private object? _targetObject;
    private object? _targetProperty;

    /// <summary>
    /// Clave de traducción (ej: "Common.Ok", "Auth.Login").
    /// </summary>
    public string Key
    {
        get => _key;
        set => _key = value ?? string.Empty;
    }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (string.IsNullOrWhiteSpace(_key))
            return string.Empty;

        // Obtener el objetivo del binding para poder actualizar dinámicamente
        var target = serviceProvider?.GetService(typeof(IProvideValueTarget)) as IProvideValueTarget;
        _targetObject = target?.TargetObject;
        _targetProperty = target?.TargetProperty;

        // Retornar valor traducido inicial
        var translation = LocaleManager.Instance.GetTranslation(_key);

        // Crear un binding a LocaleManager.CurrentLanguage para hot-swapping
        if (_targetObject != null && _targetProperty is DependencyProperty dp)
        {
            var binding = new Binding("CurrentLanguage")
            {
                Source = LocaleManager.Instance,
                Mode = BindingMode.OneWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                Converter = new TranslationConverter(_key)
            };

            return binding.ProvideValue(serviceProvider);
        }

        // Fallback si no es DependencyProperty (ej: content de TextBlock en template)
        return translation;
    }
}

/// <summary>
/// Convertidor IValueConverter que obtiene traducciones al cambiar el idioma.
/// </summary>
public sealed class TranslationConverter : IValueConverter
{
    private readonly string _key;

    public TranslationConverter(string key) => _key = key;

    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
    {
        // 'value' es CurrentLanguage (cambia cuando se modifica el idioma)
        return LocaleManager.Instance.GetTranslation(_key);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => throw new NotImplementedException();
}

/// <summary>
/// MarkupExtension para comportamiento en attached properties.
/// Alternativa para elementos que no soportan direct binding.
/// </summary>
public static class LocalizeExtension
{
    public static readonly DependencyProperty KeyProperty = DependencyProperty.RegisterAttached(
        "Key",
        typeof(string),
        typeof(LocalizeExtension),
        new PropertyMetadata(null, OnKeyChanged));

    public static string? GetKey(DependencyObject obj) => (string?)obj.GetValue(KeyProperty);
    public static void SetKey(DependencyObject obj, string? value) => obj.SetValue(KeyProperty, value);

    private static void OnKeyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is not string key || string.IsNullOrWhiteSpace(key))
            return;

        UpdateControlContent(d, key);

        // Suscribirse a cambios de idioma para actualizar automáticamente
        LocaleManager.Instance.PropertyChanged -= (sender, args) =>
        {
            if (args.PropertyName == nameof(LocaleManager.CurrentLanguage))
                UpdateControlContent(d, key);
        };

        LocaleManager.Instance.PropertyChanged += (sender, args) =>
        {
            if (args.PropertyName == nameof(LocaleManager.CurrentLanguage))
                UpdateControlContent(d, key);
        };
    }

    private static void UpdateControlContent(DependencyObject d, string key)
    {
        var translation = LocaleManager.Instance.GetTranslation(key);

        switch (d)
        {
            case System.Windows.Controls.TextBlock tb:
                tb.Text = translation;
                break;

            case System.Windows.Controls.Button btn:
                btn.Content = translation;
                break;

            case System.Windows.Controls.TextBox tb:
                tb.Text = translation;
                break;

            case System.Windows.Controls.CheckBox cb:
                cb.Content = translation;
                break;

            case System.Windows.Controls.RadioButton rb:
                rb.Content = translation;
                break;

            case System.Windows.Controls.Label lbl:
                lbl.Content = translation;
                break;

            case System.Windows.Controls.MenuItem mi:
                mi.Header = translation;
                break;

            case System.Windows.Window window:
                window.Title = translation;
                break;

            case System.Windows.Controls.Page page:
                page.Title = translation;
                break;

            case System.Windows.Controls.GroupBox gb:
                gb.Header = translation;
                break;

            case System.Windows.Controls.TabItem ti:
                ti.Header = translation;
                break;
        }
    }
}
