using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Presentation.Localization;
using System.Windows.Data;

namespace OS.Presentation.UI.Views;

public partial class SurgicalSchedulingPage : Page
{
    public SurgicalSchedulingPage()
    {
        InitializeComponent();
        UiPageLocalizer.LocalizePage(this);
        _schedulingService = App.ServiceProvider.GetRequiredService<ISurgicalSchedulingService>();
        ScheduleGrid.AutoGenerateColumns = false;
        if (ScheduleGrid.Columns.Count == 0)
        {
            ScheduleGrid.Columns.Add(new DataGridTextColumn { Binding = new Binding("ScheduledDateTime"), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
            ScheduleGrid.Columns.Add(new DataGridTextColumn { Binding = new Binding("OperatingRoomNumber"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            ScheduleGrid.Columns.Add(new DataGridTextColumn { Binding = new Binding("SurgeonId"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            ScheduleGrid.Columns.Add(new DataGridTextColumn { Binding = new Binding("Status"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            ScheduleGrid.Columns.Add(new DataGridTextColumn { Binding = new Binding("PatientId"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        }
        SchedulesGrid_Loaded(this, new RoutedEventArgs());
        LoadSchedules(DateTime.Now.Date);
    }

    private void SchedulesGrid_Loaded(object sender, RoutedEventArgs e)
    {
        if (ScheduleGrid.Columns.Count < 5)
            return;
        ScheduleGrid.Columns[0].Header = ViewStrings.Get("Col_DateTime");
        ScheduleGrid.Columns[1].Header = ViewStrings.Get("Col_OperatingRoom");
        ScheduleGrid.Columns[2].Header = ViewStrings.Get("Col_Surgeon");
        ScheduleGrid.Columns[3].Header = ViewStrings.Get("Col_Status");
        ScheduleGrid.Columns[4].Header = ViewStrings.Get("Col_Patient");
    }

    private readonly ISurgicalSchedulingService _schedulingService;

    private async void LoadSchedules(DateTime date)
    {
        try
        {
            var schedules = await _schedulingService.GetSchedulesByDateAsync(date);
            ScheduleGrid.ItemsSource = new List<SurgerySchedule>(schedules);
            ComplianceSummaryText.Text = BuildComplianceSummary(schedules);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, ViewStrings.Get("App_Title"), MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private string BuildComplianceSummary(IEnumerable<SurgerySchedule> schedules)
    {
        var warnings = new List<string>();
        foreach (var schedule in schedules)
        {
            if (schedule.SurgeonId == Guid.Empty)
                warnings.Add($"Schedule {schedule.Id} is missing assigned surgeon.");

            if (string.IsNullOrWhiteSpace(schedule.OperatingRoomNumber))
                warnings.Add($"Schedule {schedule.Id} is missing operating room assignment.");

            if (schedule.Status == SurgicalWorkflowStatus.Procedimiento && schedule.AnesthesiologistId == null)
                warnings.Add($"Schedule {schedule.Id} is in surgery workflow without an anesthesiologist assigned.");
        }

        if (!warnings.Any())
            return "All surgical schedules for the selected day meet the minimum compliance checks.";

        return string.Join(" \n", warnings);
    }

    private void DateSelector_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DateSelector.SelectedDate.HasValue)
        {
            LoadSchedules(DateSelector.SelectedDate.Value.Date);
        }
    }
}
