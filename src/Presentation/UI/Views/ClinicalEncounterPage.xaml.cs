using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Presentation.Localization;

namespace OS.Presentation.UI.Views;

public partial class ClinicalEncounterPage : Page
{
    private readonly IClinicalEncounterService _encounterService;
    private readonly IClinicalAlertService _alertService;
    private ClinicalEncounter? _currentEncounter;
    private ClinicalAlert? _selectedAlert;
    private readonly Dictionary<string, TextBox> _dynamicInputs = new(StringComparer.OrdinalIgnoreCase);

    public ClinicalEncounterPage()
    {
        InitializeComponent();
        UiPageLocalizer.LocalizePage(this);
        _encounterService = App.ServiceProvider.GetRequiredService<IClinicalEncounterService>();
        _alertService = App.ServiceProvider.GetRequiredService<IClinicalAlertService>();
    }

    private async void LoadEncounterButton_Click(object sender, RoutedEventArgs e)
    {
        if (!Guid.TryParse(EncounterIdInput.Text, out var encounterId))
        {
            ValidationMessage.Text = "Enter a valid encounter ID.";
            return;
        }

        _currentEncounter = await _encounterService.GetByIdAsync(encounterId);
        if (_currentEncounter == null)
        {
            ValidationMessage.Text = "Encounter not found.";
            return;
        }

        var alerts = (await _alertService.GetAlertsByPatientAsync(_currentEncounter.PatientId))
            .Where(a => a.Status == "Pending" || a.Status == "Active" || a.Status == "Viewed")
            .ToList();

        AlertList.ItemsSource = alerts;
        SelectedAlertDetails.Text = string.Empty;
        ResolveAlertButton.IsEnabled = false;
        IgnoreAlertButton.IsEnabled = false;
        await LoadDynamicRuntimeAsync(_currentEncounter.Id);
        ValidationMessage.Text = $"Loaded encounter {encounterId}. Active alerts: {alerts.Count}.";
    }

    private async Task LoadDynamicRuntimeAsync(Guid encounterId)
    {
        DynamicFormHost.Children.Clear();
        _dynamicInputs.Clear();

        var runtime = await _encounterService.GetSpecialtyRuntimeDefinitionAsync(encounterId);
        var values = await _encounterService.GetSpecialtyFieldValuesAsync(encounterId);

        foreach (var field in runtime.Fields.OrderBy(x => x.Order).ThenBy(x => x.Label).ThenBy(x => x.Name))
        {
            if (string.IsNullOrWhiteSpace(field.Name))
                continue;

            var label = new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(field.Label) ? field.Name : field.Label,
                Margin = new Thickness(0, 8, 0, 2)
            };

            var input = new TextBox
            {
                Tag = field.Name,
                MinHeight = string.Equals(field.Type, "textarea", StringComparison.OrdinalIgnoreCase) ? 72 : 30,
                AcceptsReturn = string.Equals(field.Type, "textarea", StringComparison.OrdinalIgnoreCase),
                TextWrapping = TextWrapping.Wrap,
                Text = values.TryGetValue(field.Name, out var value) ? value ?? string.Empty : string.Empty
            };

            DynamicFormHost.Children.Add(label);
            DynamicFormHost.Children.Add(input);
            _dynamicInputs[field.Name] = input;
        }

        if (runtime.Widgets.Count > 0)
        {
            DynamicFormHost.Children.Add(new TextBlock
            {
                Text = string.Join(" | ", runtime.Widgets.OrderBy(x => x.Order).Select(x => string.IsNullOrWhiteSpace(x.WidgetType) ? x.Name : x.WidgetType)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 12, 0, 0)
            });
        }
    }

    private void AlertList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectedAlert = AlertList.SelectedItem as ClinicalAlert;
        if (_selectedAlert == null)
        {
            SelectedAlertDetails.Text = string.Empty;
            ResolveAlertButton.IsEnabled = false;
            IgnoreAlertButton.IsEnabled = false;
            return;
        }

        SelectedAlertDetails.Text = $"Type: {_selectedAlert.AlertType}\nStatus: {_selectedAlert.Status}\nMessage: {_selectedAlert.Message}";
        ResolveAlertButton.IsEnabled = true;
        IgnoreAlertButton.IsEnabled = true;
    }

    private async void ResolveAlertButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedAlert == null)
            return;

        await _alertService.ResolveAlertAsync(_selectedAlert.Id, Guid.Empty);
        ValidationMessage.Text = "Alert resolved.";
        LoadEncounterButton_Click(sender, e);
    }

    private async void IgnoreAlertButton_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedAlert == null)
            return;

        await _alertService.IgnoreAlertAsync(_selectedAlert.Id, Guid.Empty, "Ignored in clinical view.");
        ValidationMessage.Text = "Alert ignored.";
        LoadEncounterButton_Click(sender, e);
    }

    private async void ValidatePrescriptionButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentEncounter == null)
        {
            ValidationMessage.Text = "Load an encounter first.";
            return;
        }

        var warnings = await _encounterService.ValidatePrescriptionAsync(_currentEncounter.Id, PrescriptionInput.Text);
        ValidationMessage.Text = warnings.Any()
            ? string.Join("\n", warnings)
            : "No warnings detected.";
    }

    private async void AddPrescriptionButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentEncounter == null)
        {
            ValidationMessage.Text = "Load an encounter first.";
            return;
        }

        await _encounterService.AddPrescriptionAsync(_currentEncounter.Id, PrescriptionInput.Text, Guid.Empty);
        ValidationMessage.Text = "Prescription added and warnings recorded as alerts.";
        LoadEncounterButton_Click(sender, e);
    }

    private async void SaveDynamicFieldsButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentEncounter == null)
        {
            ValidationMessage.Text = "Load an encounter first.";
            return;
        }

        var values = _dynamicInputs.ToDictionary(x => x.Key, x => (string?)x.Value.Text, StringComparer.OrdinalIgnoreCase);
        await _encounterService.ApplySpecialtyFieldValuesAsync(_currentEncounter.Id, values);
        ValidationMessage.Text = "Specialty fields saved.";
    }

    private async void PrintNoteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_currentEncounter == null)
        {
            ValidationMessage.Text = "Load an encounter first.";
            return;
        }

        PrintPreview.Text = await _encounterService.RenderPrintTemplateAsync(_currentEncounter.Id, "Note");
    }
}
