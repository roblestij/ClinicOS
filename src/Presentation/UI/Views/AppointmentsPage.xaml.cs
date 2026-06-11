using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Presentation.Localization;

namespace OS.Presentation.UI.Views;

public partial class AppointmentsPage : Page
{
    private readonly IAppointmentService _appointments;

    public AppointmentsPage()
    {
        InitializeComponent();
        UiPageLocalizer.LocalizePage(this);
        _appointments = App.ServiceProvider.GetRequiredService<IAppointmentService>();
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        var from = DateTime.UtcNow.Date.AddDays(-1);
        var to = DateTime.UtcNow.Date.AddDays(30);
        var appointments = (await _appointments.GetAgendaAsync(from, to))
            .Take(200)
            .Select(a => new AppointmentRow(
                a.Id,
                a.AppointmentDate,
                a.Patient != null ? a.Patient.FullName : "-",
                a.Doctor != null ? a.Doctor.FullName : "-",
                a.DurationMinutes,
                a.Status.ToString(),
                a.Reason ?? string.Empty))
            .ToList();

        AppointmentsDataGrid.ItemsSource = appointments;
        SummaryText.Text = $"{appointments.Count} citas cargadas. Mostrando las próximas 200 por fecha.";
    }

    private async void RefreshButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        await LoadAsync();
    }

    private async void CompleteSelectedButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (AppointmentsDataGrid.SelectedItem is not AppointmentRow row)
            return;

        await _appointments.CompleteAsync(row.Id, OS.Application.Current.UserId);
        await LoadAsync();
    }

    private async void CancelSelectedButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (AppointmentsDataGrid.SelectedItem is not AppointmentRow row)
            return;

        await _appointments.CancelAsync(row.Id, "Cancelada desde agenda", OS.Application.Current.UserId);
        await LoadAsync();
    }

    private sealed record AppointmentRow(
        Guid Id,
        DateTime AppointmentDate,
        string PatientName,
        string DoctorName,
        int DurationMinutes,
        string Status,
        string Reason);
}
