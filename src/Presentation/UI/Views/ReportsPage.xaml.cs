using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OS.Infrastructure.Data;
using OS.Presentation.Localization;

namespace OS.Presentation.UI.Views;

public partial class ReportsPage : Page
{
    private readonly ClinicDbContext _db;

    public ReportsPage()
    {
        InitializeComponent();
        UiPageLocalizer.LocalizePage(this);
        _db = App.ServiceProvider.GetRequiredService<ClinicDbContext>();
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        PatientsCountText.Text = (await _db.Patients.CountAsync()).ToString();
        AppointmentsCountText.Text = (await _db.Appointments.CountAsync()).ToString();
        MedicalRecordsCountText.Text = (await _db.MedicalRecords.CountAsync()).ToString();
        AuditCountText.Text = (await _db.AuditLogs.CountAsync()).ToString();

        RecentAuditGrid.ItemsSource = await _db.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAt)
            .Take(100)
            .Select(a => new AuditRow(a.CreatedAt, a.EntityType, a.Action, a.CreatedBy, a.Hash))
            .ToListAsync();
    }

    private async void RefreshButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        await LoadAsync();
    }

    private sealed record AuditRow(DateTime CreatedAt, string EntityType, string Action, Guid? CreatedBy, string Hash);
}
