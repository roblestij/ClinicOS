using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Domain.Entities;

namespace OS.Presentation.UI.Views;

public partial class AuditTrailPage : Page
{
    private readonly IAuditService _auditService;
    private readonly IPrivacyRightsService _privacyRightsService;
    private readonly IClinicalSignatureService _signatureService;
    private List<AuditLog> _allAuditLogs = new();

    public AuditTrailPage()
    {
        InitializeComponent();
        _auditService = App.ServiceProvider.GetRequiredService<IAuditService>();
        _privacyRightsService = App.ServiceProvider.GetRequiredService<IPrivacyRightsService>();
        _signatureService = App.ServiceProvider.GetRequiredService<IClinicalSignatureService>();
    }

    private async void Page_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await LoadAuditLogsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error cargando el trail de auditoría: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task LoadAuditLogsAsync()
    {
        _allAuditLogs = (await _auditService.GetRecentAuditLogsAsync(500)).ToList();
        AuditGrid.ItemsSource = _allAuditLogs;
        SelectedLogSummary.Text = $"Loaded {_allAuditLogs.Count} logs. Select one to inspect.";
    }

    private void FilterChanged(object sender, TextChangedEventArgs e)
    {
        ApplyAuditFilters();
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyAuditFilters();
    }

    private void ApplyAuditFilters()
    {
        var filtered = _allAuditLogs.AsEnumerable();

        var search = SearchTextBox.Text.Trim();
        if (!string.IsNullOrWhiteSpace(search))
        {
            filtered = filtered.Where(log =>
                log.Action.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                log.EntityType.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (log.EntityId != null && log.EntityId.Contains(search, StringComparison.OrdinalIgnoreCase)));
        }

        var entityType = EntityTypeTextBox.Text.Trim();
        if (!string.IsNullOrWhiteSpace(entityType))
            filtered = filtered.Where(log => log.EntityType.Contains(entityType, StringComparison.OrdinalIgnoreCase));

        var action = ActionTextBox.Text.Trim();
        if (!string.IsNullOrWhiteSpace(action))
            filtered = filtered.Where(log => log.Action.Contains(action, StringComparison.OrdinalIgnoreCase));

        var patientId = PatientIdTextBox.Text.Trim();
        if (!string.IsNullOrWhiteSpace(patientId))
            filtered = filtered.Where(log => (log.EntityId ?? string.Empty).Contains(patientId, StringComparison.OrdinalIgnoreCase));

        AuditGrid.ItemsSource = filtered.ToList();
    }

    private void AuditGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AuditGrid.SelectedItem is not AuditLog selectedLog)
            return;

        SelectedLogSummary.Text = $"{selectedLog.CreatedAt:yyyy-MM-dd HH:mm:ss} | User {selectedLog.CreatedBy} | {selectedLog.Action} on {selectedLog.EntityType} [{selectedLog.EntityId}]";
    }

    private async void RefreshAuditButton_Click(object sender, RoutedEventArgs e)
    {
        await LoadAuditLogsAsync();
    }

    private async void ValidateHashButton_Click(object sender, RoutedEventArgs e)
    {
        if (AuditGrid.SelectedItem is not AuditLog selectedLog)
            return;

        try
        {
            var valid = await _auditService.ValidateAuditLogIntegrityAsync(selectedLog);
            MessageBox.Show(valid ? "El hash es válido. La cadena de auditoría es íntegra." : "La verificación de integridad falló.", "Verificación de Hash", MessageBoxButton.OK, valid ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error verificando integridad: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void VerifySignatureButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var document = Encoding.UTF8.GetBytes(DocumentContentTextBox.Text ?? string.Empty);
            var signature = SignatureTextBox.Text.Trim();
            var publicKey = Encoding.UTF8.GetBytes(PublicKeyTextBox.Text.Trim());

            if (string.IsNullOrWhiteSpace(signature) || publicKey.Length == 0)
            {
                MessageBox.Show("Firma o clave pública inválida.", "Firma", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var valid = await _signatureService.VerifySignatureAsync(document, signature, publicKey);
            MessageBox.Show(valid ? "La firma es válida." : "La firma no es válida.", "Verificación de Firma", MessageBoxButton.OK, valid ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error durante verificación de firma: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void OpenArcoRequestButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!Guid.TryParse(ArcoPatientIdTextBox.Text.Trim(), out var patientId))
            {
                MessageBox.Show("Ingrese un Patient ID válido para ARCO.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (ArcoRequestTypeCombo.SelectedItem is not ComboBoxItem item)
                return;

            var requestType = item.Content.ToString() ?? string.Empty;
            var arcoType = requestType switch
            {
                "Access" => ArcoRequestType.Access,
                "Rectification" => ArcoRequestType.Rectification,
                "Cancellation" => ArcoRequestType.Cancellation,
                "Opposition" => ArcoRequestType.Opposition,
                _ => ArcoRequestType.Access
            };

            var request = await _privacyRightsService.OpenArcoRequestAsync(patientId, arcoType);
            ArcoRequestIdTextBox.Text = request.Id.ToString();
            MessageBox.Show($"Solicitud ARCO abierta: {request.Id}", "ARCO", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"No se pudo abrir la solicitud ARCO: {ex.Message}", "ARCO", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ResolveArcoRequestButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!Guid.TryParse(ArcoRequestIdTextBox.Text.Trim(), out var requestId))
            {
                MessageBox.Show("Ingrese un ARCO Request ID válido.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var notes = ArcoResolutionTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(notes))
            {
                MessageBox.Show("Ingrese notas de resolución.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            await _privacyRightsService.ResolveArcoRequestAsync(requestId, notes);
            MessageBox.Show("Solicitud ARCO resuelta.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"No se pudo resolver la solicitud ARCO: {ex.Message}", "ARCO", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ExportPatientDataButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!Guid.TryParse(ArcoPatientIdTextBox.Text.Trim(), out var patientId))
            {
                MessageBox.Show("Ingrese un Patient ID válido para exportar datos.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var json = await _privacyRightsService.ExportPatientDataAsync(patientId, OS.Application.Current.UserId.ToString());
            Clipboard.SetText(json);
            MessageBox.Show($"Datos exportados y copiados al portapapeles ({json.Length} caracteres).", "ARCO", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"No se pudo exportar los datos del paciente: {ex.Message}", "ARCO", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
