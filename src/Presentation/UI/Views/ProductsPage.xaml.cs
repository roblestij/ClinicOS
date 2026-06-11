using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Domain.Interfaces;
using OS.Presentation.Localization;

namespace OS.Presentation.UI.Views;

public partial class ProductsPage : Page
{
    private readonly IProductService _productService;
    private readonly IRuntimeAccessPolicy _accessPolicy;

    public ProductsPage()
    {
        InitializeComponent();
        UiPageLocalizer.LocalizePage(this);
        _productService = App.ServiceProvider.GetRequiredService<IProductService>();
        _accessPolicy = App.ServiceProvider.GetRequiredService<IRuntimeAccessPolicy>();
        SearchBox.PlaceholderText = ViewStrings.Get("Page_Products_Search");
        StockAlert.Title = ViewStrings.Get("Page_Products_StockAlertTitle");
        StockAlert.Message = ViewStrings.Get("Page_Products_StockAlertMessage");
        ApplyAccessPolicy();
        LoadProducts();
    }

    private void ProductsDataGrid_Loaded(object sender, RoutedEventArgs e)
    {
        ColCode.Header = ViewStrings.Get("Col_Code");
        ColName.Header = ViewStrings.Get("Col_Name");
        ColCategory.Header = ViewStrings.Get("Col_Category");
        ColPrice.Header = ViewStrings.Get("Col_Price");
        ColStock.Header = ViewStrings.Get("Col_Stock");
        ColMinStock.Header = ViewStrings.Get("Col_MinStock");
        ColActive.Header = ViewStrings.Get("Col_Active");
        ColActions.Header = ViewStrings.Get("Col_Actions");
    }

    private void ApplyAccessPolicy()
    {
        AddButton.IsEnabled = !_accessPolicy.IsReadOnly;
        AddButton.ToolTip = _accessPolicy.IsReadOnly ? _accessPolicy.Reason : null;
    }

    private async void LoadProducts()
    {
        try
        {
            var products = await _productService.GetAllAsync();
            ProductsDataGrid.ItemsSource = products;
            StockAlert.IsOpen = products.Any(p => p.StockQuantity <= p.MinStockLevel);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(ex.Message, ViewStrings.Get("App_Title"), MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var products = string.IsNullOrWhiteSpace(SearchBox.Text)
            ? await _productService.GetAllAsync()
            : await _productService.SearchAsync(SearchBox.Text);
        ProductsDataGrid.ItemsSource = products;
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        System.Windows.MessageBox.Show(
            ViewStrings.Get("Error_ValidationRequired"),
            ViewStrings.Get("App_Title"),
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void EditButton_Click(object sender, RoutedEventArgs e)
    {
        if (_accessPolicy.IsReadOnly)
            System.Windows.MessageBox.Show(_accessPolicy.Reason, ViewStrings.Get("Error_ReadOnlyMode"), MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_accessPolicy.IsReadOnly)
        {
            System.Windows.MessageBox.Show(_accessPolicy.Reason, ViewStrings.Get("Error_ReadOnlyMode"), MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (sender is FrameworkElement element && element.Tag is Guid id)
        {
            await _productService.DeleteAsync(id);
            LoadProducts();
        }
    }
}
