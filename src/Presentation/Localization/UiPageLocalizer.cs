using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;

namespace OS.Presentation.Localization;

public static class UiPageLocalizer
{
    public static void LocalizePage(Page page)
    {
        page.Loaded += (_, _) => LocalizedText.ApplyTree(page);
        if (!string.IsNullOrWhiteSpace(page.Title))
            page.Title = LocalizedText.Resolve(page.Title);
    }

    public static void LocalizeWindow(Window window)
    {
        window.Loaded += (_, _) => LocalizedText.ApplyTree(window);
    }

    public static void LocalizeDataGridHeaders(DataGrid grid, params (string columnKey, string resourceKey)[] headers)
    {
        var loc = App.ServiceProvider.GetRequiredService<ILocalizationService>();
        foreach (var (columnKey, resourceKey) in headers)
        {
            foreach (var column in grid.Columns)
            {
                if (column is DataGridTextColumn textColumn && textColumn.Binding is System.Windows.Data.Binding binding
                    && binding.Path.Path == columnKey)
                {
                    textColumn.Header = loc.GetString(resourceKey);
                }
            }
        }
    }
}
