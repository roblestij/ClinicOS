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

public partial class AuthorizedPersonnelPage : Page
{
    private readonly IAuthorizedPersonnelService _personnelService;
    private readonly IUserService _userService;
    private List<AuthorizedPersonnelDto> _personnelList = new();

    public AuthorizedPersonnelPage()
    {
        InitializeComponent();
        OS.Presentation.Localization.UiPageLocalizer.LocalizePage(this);
        _personnelService = App.ServiceProvider.GetRequiredService<IAuthorizedPersonnelService>();
        _userService = App.ServiceProvider.GetRequiredService<IUserService>();

        LoadUsersAsync();
        LoadPersonnelAsync();
        HireDatePicker.SelectedDate = DateTime.UtcNow.Date;
    }

    private void PersonnelDataGrid_Loaded(object sender, RoutedEventArgs e)
    {
        if (PersonnelDataGrid.Columns.Count < 7)
            return;

        PersonnelDataGrid.Columns[0].Header = ViewStrings.Get("Col_User");
        PersonnelDataGrid.Columns[1].Header = ViewStrings.Get("Col_Email");
        PersonnelDataGrid.Columns[2].Header = ViewStrings.Get("Col_EmployeeNumber");
        PersonnelDataGrid.Columns[3].Header = ViewStrings.Get("Col_Department");
        PersonnelDataGrid.Columns[4].Header = ViewStrings.Get("Col_Position");
        PersonnelDataGrid.Columns[5].Header = ViewStrings.Get("Col_Status");
        PersonnelDataGrid.Columns[6].Header = ViewStrings.Get("Col_HireDate");
    }

    private async void LoadUsersAsync()
    {
        try
        {
            var users = await _userService.GetAllAsync();
            UserComboBox.ItemsSource = users.OrderBy(u => u.Username).ToList();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to load users: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void LoadPersonnelAsync()
    {
        try
        {
            _personnelList = await _personnelService.GetAllAsync();
            PersonnelDataGrid.ItemsSource = _personnelList;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to load authorized personnel: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        LoadPersonnelAsync();
    }

    private void ToggleCreatePanel_Click(object sender, RoutedEventArgs e)
    {
        CreateCard.Visibility = CreateCard.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
    }

    private async void CreatePersonnelButton_Click(object sender, RoutedEventArgs e)
    {
        if (UserComboBox.SelectedValue == null || Guid.TryParse(UserComboBox.SelectedValue.ToString(), out var userId) == false)
        {
            MessageBox.Show("Please select a valid user before creating authorized personnel.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(EmployeeNumberTextBox.Text))
        {
            MessageBox.Show("Employee number is required.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var dto = new CreateAuthorizedPersonnelDto
            {
                UserId = userId,
                EmployeeNumber = EmployeeNumberTextBox.Text.Trim(),
                Department = DepartmentTextBox.Text.Trim(),
                Position = PositionTextBox.Text.Trim(),
                HireDate = HireDatePicker.SelectedDate ?? DateTime.UtcNow.Date,
                Notes = NotesTextBox.Text.Trim()
            };

            await _personnelService.CreateAuthorizedPersonnelAsync(dto);
            MessageBox.Show("Authorized personnel created successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            ClearCreateForm();
            CreateCard.Visibility = Visibility.Collapsed;
            LoadPersonnelAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to create authorized personnel: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ClearCreateForm()
    {
        UserComboBox.SelectedIndex = -1;
        EmployeeNumberTextBox.Clear();
        DepartmentTextBox.Clear();
        PositionTextBox.Clear();
        HireDatePicker.SelectedDate = DateTime.UtcNow.Date;
        NotesTextBox.Clear();
    }

    private AuthorizedPersonnelDto? GetSelectedPersonnel()
    {
        return PersonnelDataGrid.SelectedItem as AuthorizedPersonnelDto;
    }

    private async void ActivateButton_Click(object sender, RoutedEventArgs e)
    {
        var selected = GetSelectedPersonnel();
        if (selected == null)
        {
            MessageBox.Show("Select a personnel record first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _personnelService.ActivateAsync(selected.Id, Guid.Empty);
            MessageBox.Show("Authorized personnel activated.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            LoadPersonnelAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to activate personnel: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void DeactivateButton_Click(object sender, RoutedEventArgs e)
    {
        var selected = GetSelectedPersonnel();
        if (selected == null)
        {
            MessageBox.Show("Select a personnel record first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _personnelService.DeactivateAsync(selected.Id, Guid.Empty);
            MessageBox.Show("Authorized personnel deactivated.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            LoadPersonnelAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to deactivate personnel: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void SuspendButton_Click(object sender, RoutedEventArgs e)
    {
        var selected = GetSelectedPersonnel();
        if (selected == null)
        {
            MessageBox.Show("Select a personnel record first.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _personnelService.SuspendAsync(selected.Id, Guid.Empty);
            MessageBox.Show("Authorized personnel suspended.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            LoadPersonnelAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to suspend personnel: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
