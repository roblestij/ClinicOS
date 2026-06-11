using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Presentation.Localization;

namespace OS.Presentation.UI.Views;

public partial class PharmacyPage : Page
{
    private readonly IPharmacyService _pharmacyService;

    public PharmacyPage()
    {
        InitializeComponent();
        UiPageLocalizer.LocalizePage(this);
        
        _pharmacyService = App.ServiceProvider.GetRequiredService<IPharmacyService>();
        Loaded += PharmacyPage_Loaded;
    }

    private async void PharmacyPage_Loaded(object sender, RoutedEventArgs e)
    {
        await LoadInventoryAsync();
    }

    private async void RefreshInventoryButton_Click(object sender, RoutedEventArgs e)
    {
        await LoadInventoryAsync();
    }

    private async Task LoadInventoryAsync()
    {
        try
        {
            var inventory = await _pharmacyService.GetInventoryAsync();
            InventoryGrid.ItemsSource = inventory;
            DispensingGrid.ItemsSource = await _pharmacyService.GetDispensingHistoryAsync();
            MovementsGrid.ItemsSource = await _pharmacyService.GetStockMovementsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error al cargar el inventario: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void EntryButton_Click(object sender, RoutedEventArgs e)
    {
        if (InventoryGrid.SelectedItem is not OS.Domain.Entities.MedicationInventory medication)
            return;

        await _pharmacyService.RegisterEntryAsync(medication.Id, 1, medication.NextExpirationDate, "UI-FARMACIA", OS.Application.Current.UserId);
        await LoadInventoryAsync();
    }

    private async void ExitButton_Click(object sender, RoutedEventArgs e)
    {
        if (InventoryGrid.SelectedItem is not OS.Domain.Entities.MedicationInventory medication)
            return;

        await _pharmacyService.RegisterExitAsync(medication.Id, 1, "Salida registrada desde farmacia", OS.Application.Current.UserId);
        await LoadInventoryAsync();
    }
}
