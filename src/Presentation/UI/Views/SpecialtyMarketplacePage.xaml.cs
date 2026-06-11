using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using OS.Application.Interfaces;
using OS.Domain.Entities;

namespace OS.Presentation.UI.Views;

public partial class SpecialtyMarketplacePage : Page
{
    private readonly ISpecialtyMarketplaceService _marketplaceService;

    public SpecialtyMarketplacePage()
    {
        InitializeComponent();
        _marketplaceService = App.ServiceProvider.GetRequiredService<ISpecialtyMarketplaceService>();
        LoadData();
    }

    private async void LoadData()
    {
        try
        {
            var installed = await _marketplaceService.GetInstalledPackagesAsync();
            var available = await _marketplaceService.GetAvailablePackagesAsync();

            InstalledSpecialtiesGrid.ItemsSource = installed;
            AvailableSpecialtiesGrid.ItemsSource = available;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        LoadData();
    }

    private void ImportPackage_Click(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new OpenFileDialog
        {
            Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
            Title = "Select Specialty Package"
        };

        if (openFileDialog.ShowDialog() == true)
        {
            try
            {
                var packageJson = File.ReadAllText(openFileDialog.FileName);
                var package = _marketplaceService.ImportPackageAsync(packageJson).Result;

                if (_marketplaceService.ValidatePackageAsync(package).Result)
                {
                    if (_marketplaceService.InstallPackageAsync(package).Result)
                    {
                        MessageBox.Show("Package installed successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                        LoadData();
                    }
                    else
                    {
                        MessageBox.Show("Failed to install package.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                else
                {
                    MessageBox.Show("Package validation failed.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error importing package: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void Install_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.DataContext is SpecialtyPackage package)
        {
            try
            {
                if (_marketplaceService.InstallPackageAsync(package).Result)
                {
                    MessageBox.Show("Package installed successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadData();
                }
                else
                {
                    MessageBox.Show("Failed to install package.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error installing package: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void Uninstall_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.DataContext is SpecialtyPackage package)
        {
            var result = MessageBox.Show($"Are you sure you want to uninstall {package.Name}?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    if (_marketplaceService.UninstallPackageAsync(package.SpecialtyCode).Result)
                    {
                        MessageBox.Show("Package uninstalled successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                        LoadData();
                    }
                    else
                    {
                        MessageBox.Show("Failed to uninstall package.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error uninstalling package: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }

    private void Upgrade_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.DataContext is SpecialtyPackage package)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                Title = "Select Upgrade Package"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    var packageJson = File.ReadAllText(openFileDialog.FileName);
                    if (_marketplaceService.UpgradePackageAsync(package.SpecialtyCode, packageJson).Result)
                    {
                        MessageBox.Show("Package upgraded successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                        LoadData();
                    }
                    else
                    {
                        MessageBox.Show("Failed to upgrade package.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error upgrading package: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
