using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Domain.Entities;

namespace OS.Presentation.UI.Views;

public partial class ReceptionPage : Page
{
    private readonly IAppointmentService _appointmentService;
    private readonly IPatientService _patientService;
    private readonly IAuditService _auditService;
    private IReadOnlyList<Appointment> _allAppointments = Array.Empty<Appointment>();

    public ReceptionPage()
    {
        InitializeComponent();
        _appointmentService = App.ServiceProvider.GetRequiredService<IAppointmentService>();
        _patientService = App.ServiceProvider.GetRequiredService<IPatientService>();
        _auditService = App.ServiceProvider.GetRequiredService<IAuditService>();
        AppointmentDatePicker.SelectedDate = DateTime.Today;
    }

    private async void Page_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await LoadAppointmentsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading reception schedule: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task LoadAppointmentsAsync()
    {
        var selectedDate = AppointmentDatePicker.SelectedDate ?? DateTime.Today;
        var fromUtc = DateTime.SpecifyKind(selectedDate.Date, DateTimeKind.Utc);
        var toUtc = fromUtc.AddDays(1);

        _allAppointments = await _appointmentService.GetAgendaAsync(fromUtc, toUtc);
        AppointmentsGrid.ItemsSource = _allAppointments;
        UpdateSummaryLabels();
        ApplyFilters();
    }

    private void UpdateSummaryLabels()
    {
        TotalAppointmentsLabel.Text = _allAppointments.Count.ToString();
        ScheduledCountLabel.Text = _allAppointments.Count(a => a.Status == AppointmentStatus.Scheduled).ToString();
        CompletedCountLabel.Text = _allAppointments.Count(a => a.Status == AppointmentStatus.Completed).ToString();
    }

    private void ApplyFilters()
    {
        var filter = PatientSearchBox.Text.Trim();
        var filtered = _allAppointments.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(filter))
        {
            filtered = filtered.Where(a =>
                a.Patient?.FullName?.Contains(filter, StringComparison.OrdinalIgnoreCase) == true ||
                a.PatientId.ToString().Contains(filter, StringComparison.OrdinalIgnoreCase));
        }

        AppointmentsGrid.ItemsSource = filtered.ToList();
    }

    private void SearchAppointmentsButton_Click(object sender, RoutedEventArgs e)
    {
        ApplyFilters();
    }

    private async void RefreshAppointmentsButton_Click(object sender, RoutedEventArgs e)
    {
        await LoadAppointmentsAsync();
    }

    private void AppointmentsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AppointmentsGrid.SelectedItem is not Appointment appointment)
        {
            SelectedAppointmentSummary.Text = "Select an appointment to see details.";
            return;
        }

        SelectedAppointmentSummary.Text = $"{appointment.Patient?.FullName ?? appointment.PatientId.ToString()} - {appointment.AppointmentDate:yyyy-MM-dd HH:mm}\nStatus: {appointment.Status}\nReason: {appointment.Reason}";
    }

    private async void ViewPatientButton_Click(object sender, RoutedEventArgs e)
    {
        if (AppointmentsGrid.SelectedItem is not Appointment appointment)
            return;

        try
        {
            var patient = await _patientService.GetByIdAsync(appointment.PatientId);
            if (patient == null)
            {
                MessageBox.Show("Patient data is not available.", "Reception", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBox.Show($"Patient: {patient.FirstName} {patient.LastName}\nDOB: {patient.DateOfBirth:yyyy-MM-dd}\nPhone: {patient.Phone}\nEmail: {patient.Email}", "Patient details", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to load patient data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void MarkCompleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (AppointmentsGrid.SelectedItem is not Appointment appointment)
            return;

        try
        {
            await _appointmentService.CompleteAsync(appointment.Id, OS.Application.Current.UserId);
            await _auditService.LogInfoAsync("RECEPTION", "APPOINTMENT_COMPLETED", $"Appointment {appointment.Id} completed by user {OS.Application.Current.UserId}.", OS.Application.Current.UserId);
            await LoadAppointmentsAsync();
            MessageBox.Show("Appointment marked as completed.", "Reception", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to complete appointment: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void CancelAppointmentButton_Click(object sender, RoutedEventArgs e)
    {
        if (AppointmentsGrid.SelectedItem is not Appointment appointment)
            return;

        var reason = CancelReasonTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(reason))
        {
            MessageBox.Show("Enter a cancellation reason.", "Reception", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _appointmentService.CancelAsync(appointment.Id, reason, OS.Application.Current.UserId);
            await _auditService.LogInfoAsync("RECEPTION", "APPOINTMENT_CANCELLED", $"Appointment {appointment.Id} cancelled by user {OS.Application.Current.UserId}: {reason}.", OS.Application.Current.UserId);
            await LoadAppointmentsAsync();
            MessageBox.Show("Appointment cancelled.", "Reception", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to cancel appointment: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
