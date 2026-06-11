using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.DTOs;
using OS.Application.Interfaces;

using OS.Presentation.Localization;

namespace OS.Presentation.UI.Views;

public partial class DeviceManagementPage : Page
{
    private readonly IDeviceLifecycleService _deviceService;
    private List<DeviceDto> _deviceList = new();

    public DeviceManagementPage()
    {
        InitializeComponent();
        OS.Presentation.Localization.UiPageLocalizer.LocalizePage(this);
        _deviceService = App.ServiceProvider.GetRequiredService<IDeviceLifecycleService>();
        LoadDevicesAsync();
    }

    private void DeviceDataGrid_Loaded(object sender, RoutedEventArgs e)
    {
        if (DeviceDataGrid.Columns.Count < 7)
            return;

        DeviceDataGrid.Columns[0].Header = ViewStrings.Get("Col_Id");
        DeviceDataGrid.Columns[1].Header = ViewStrings.Get("Col_Computer");
        DeviceDataGrid.Columns[2].Header = ViewStrings.Get("Col_Hwid");
        DeviceDataGrid.Columns[3].Header = ViewStrings.Get("Col_Status");
        DeviceDataGrid.Columns[4].Header = ViewStrings.Get("Col_FirstSeen");
        DeviceDataGrid.Columns[5].Header = ViewStrings.Get("Col_LastSeen");
        DeviceDataGrid.Columns[6].Header = ViewStrings.Get("Col_LicenseExpiry");
    }

    private async void LoadDevicesAsync()
    {
        try
        {
            _deviceList = await _deviceService.GetAllAsync();
            DeviceDataGrid.ItemsSource = _deviceList;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to load devices: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private DeviceDto? GetSelectedDevice()
    {
        return DeviceDataGrid.SelectedItem as DeviceDto;
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        LoadDevicesAsync();
    }

    private async void AuthorizeButton_Click(object sender, RoutedEventArgs e)
    {
        var selected = GetSelectedDevice();
        if (selected == null)
        {
            MessageBox.Show("Select a device first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var graceStart = DateTime.UtcNow;
            var graceEnd = LicenseExpiryDatePicker.SelectedDate?.ToUniversalTime();
            await _deviceService.AuthorizeDeviceAsync(selected.Id, Guid.Empty, graceStart, graceEnd, graceEnd, AdminDeviceCheckBox.IsChecked == true);
            MessageBox.Show("Device authorized successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            LoadDevicesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to authorize device: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void DenyButton_Click(object sender, RoutedEventArgs e)
    {
        var selected = GetSelectedDevice();
        if (selected == null)
        {
            MessageBox.Show("Select a device first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _deviceService.DenyDeviceAsync(selected.Id, Guid.Empty, ActionReasonTextBox.Text.Trim());
            MessageBox.Show("Device denied successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            LoadDevicesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to deny device: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void SuspendButton_Click(object sender, RoutedEventArgs e)
    {
        var selected = GetSelectedDevice();
        if (selected == null)
        {
            MessageBox.Show("Select a device first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _deviceService.SuspendDeviceAsync(selected.Id, Guid.Empty, ActionReasonTextBox.Text.Trim());
            MessageBox.Show("Device suspended successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            LoadDevicesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to suspend device: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void RevokeButton_Click(object sender, RoutedEventArgs e)
    {
        var selected = GetSelectedDevice();
        if (selected == null)
        {
            MessageBox.Show("Select a device first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _deviceService.RevokeDeviceAsync(selected.Id, Guid.Empty, ActionReasonTextBox.Text.Trim());
            MessageBox.Show("Device revoked successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            LoadDevicesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to revoke device: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ReactivateButton_Click(object sender, RoutedEventArgs e)
    {
        var selected = GetSelectedDevice();
        if (selected == null)
        {
            MessageBox.Show("Select a device first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _deviceService.ReactivateDeviceAsync(selected.Id, Guid.Empty, ActionReasonTextBox.Text.Trim());
            MessageBox.Show("Device reactivated successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            LoadDevicesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to reactivate device: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
