using System;
using System.Linq;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Domain.Entities;

using OS.Presentation.Localization;

namespace OS.Presentation.UI.Views;

public partial class PatientChartPage : Page
{
    private readonly IPatientChartService _chartService;
    private readonly IClinicalAlertService _alertService;

    public PatientChartPage()
    {
        InitializeComponent();
        OS.Presentation.Localization.UiPageLocalizer.LocalizePage(this);
        _chartService = App.ServiceProvider.GetRequiredService<IPatientChartService>();
        _alertService = App.ServiceProvider.GetRequiredService<IClinicalAlertService>();
    }

    public async void LoadPatient(Guid patientId)
    {
        try
        {
            var chart = await _chartService.GetPatientChartAsync(patientId);
            PatientName.Text = chart.Patient?.FullName ?? "-";
            Summary.Text = $"Active problems: {string.Join(", ", chart.Summary.ActiveProblems)}";
            ActiveProblemsList.ItemsSource = chart.Summary.ActiveProblems;
            AllergiesList.ItemsSource = chart.Allergies.Select(a => a.Substance).ToList();
            ChronicConditionsList.ItemsSource = chart.ChronicConditions.Select(c => c.Diagnosis).ToList();

            var alerts = (await _alertService.GetAlertsByPatientAsync(patientId))
                .Where(a => a.Status == "Pending" || a.Status == "Active" || a.Status == "Viewed")
                .ToList();

            ActiveAlertsList.ItemsSource = alerts;
            PendingFollowUpsList.ItemsSource = alerts
                .Where(a => a.AlertType == ClinicalAlertType.PreventiveFollowUp.Name)
                .Select(a => a.Message)
                .ToList();

            foreach (var alert in alerts.Where(a => a.Status == "Pending"))
            {
                await _alertService.MarkAlertViewedAsync(alert.Id, Guid.Empty);
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Unable to load patient chart: {ex.Message}", "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }
}
