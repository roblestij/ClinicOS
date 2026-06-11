using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OS.Infrastructure.Data;
using OS.Presentation.Localization;

namespace OS.Presentation.UI.Views;

public partial class MedicalRecordsPage : Page
{
    private readonly ClinicDbContext _db;

    public MedicalRecordsPage()
    {
        InitializeComponent();
        UiPageLocalizer.LocalizePage(this);
        _db = App.ServiceProvider.GetRequiredService<ClinicDbContext>();
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        var records = await _db.MedicalRecords
            .AsNoTracking()
            .Include(r => r.Patient)
            .Include(r => r.Doctor)
            .OrderByDescending(r => r.Date)
            .Take(200)
            .Select(r => new MedicalRecordRow(
                r.Date,
                r.Patient != null ? r.Patient.FullName : "-",
                r.DoctorName ?? (r.Doctor != null ? r.Doctor.FullName : "-"),
                r.DiagnosisCode,
                r.Diagnosis,
                r.IsLocked))
            .ToListAsync();

        MedicalRecordsDataGrid.ItemsSource = records;
        SummaryText.Text = $"{records.Count} notas clínicas cargadas. Mostrando las 200 más recientes.";
    }

    private async void RefreshButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        await LoadAsync();
    }

    private sealed record MedicalRecordRow(
        DateTime Date,
        string PatientName,
        string DoctorName,
        string DiagnosisCode,
        string Diagnosis,
        bool IsLocked);
}
