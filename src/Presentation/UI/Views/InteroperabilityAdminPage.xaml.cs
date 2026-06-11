using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Interoperability;
using OS.Presentation.Localization;

namespace OS.Presentation.UI.Views;

public partial class InteroperabilityAdminPage : Page
{
    private readonly IInteroperabilityAdminService _adminService;
    private readonly IReadOnlyModeService _readOnlyModeService;
    private readonly IAuditService _auditService;
    private IReadOnlyList<InteropEndpointConfiguration> _configurations = Array.Empty<InteropEndpointConfiguration>();
    private IReadOnlyList<InteropMessageEnvelope> _messages = Array.Empty<InteropMessageEnvelope>();
    private IReadOnlyList<InteropMessageEnvelope> _pendingMessages = Array.Empty<InteropMessageEnvelope>();

    public InteroperabilityAdminPage()
    {
        InitializeComponent();
        UiPageLocalizer.LocalizePage(this);
        _adminService = App.ServiceProvider.GetRequiredService<IInteroperabilityAdminService>();
        _readOnlyModeService = App.ServiceProvider.GetRequiredService<IReadOnlyModeService>();
        _auditService = App.ServiceProvider.GetRequiredService<IAuditService>();
        ProtocolTabControl.SelectedIndex = 0;
        ApplyDefaultTestPayloads();
        Loaded += async (_, _) => await RefreshAsync();
    }

    private string SelectedProtocol =>
        (ProtocolTabControl.SelectedItem as TabItem)?.Tag?.ToString() ?? InteropProtocols.Hl7V2;

    private async void RefreshButton_Click(object sender, RoutedEventArgs e) => await RefreshAsync();

    private void ProtocolTabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded)
            return;

        LoadConfigurationFields();
        ApplyDefaultTestPayloads();
    }

    private async Task RefreshAsync()
    {
        _configurations = await _adminService.GetConfigurationsAsync();
        LoadConfigurationFields();

        _messages = await _adminService.GetRecentMessagesAsync(100);
        _pendingMessages = await _adminService.GetPendingMessagesAsync();

        MessagesDataGrid.ItemsSource = _messages;
        QueueStatusDataGrid.ItemsSource = BuildQueueStatus();

        var dicomStudies = await _adminService.GetRecentDicomStudiesAsync(50);
        DicomDataGrid.ItemsSource = dicomStudies;
    }

    private IReadOnlyList<QueueStatusViewModel> BuildQueueStatus()
    {
        var allMessages = _messages.Concat(_pendingMessages)
            .GroupBy(message => message.Id)
            .Select(group => group.First())
            .ToList();

        return InteropProtocols.All.Select(protocol =>
        {
            var protocolMessages = allMessages.Where(message => message.Protocol == protocol).ToList();
            var pendingCount = protocolMessages.Count(message =>
                string.Equals(message.Status, "Pending", StringComparison.OrdinalIgnoreCase)
                || string.Equals(message.Status, "Queued", StringComparison.OrdinalIgnoreCase));
            var failedCount = protocolMessages.Count(message =>
                string.Equals(message.Status, "Failed", StringComparison.OrdinalIgnoreCase)
                || (!string.IsNullOrWhiteSpace(message.ErrorMessage)
                    && !string.Equals(message.Status, "Pending", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(message.Status, "Queued", StringComparison.OrdinalIgnoreCase)));
            var sentCount = protocolMessages.Count() - pendingCount - failedCount;
            var lastStatus = protocolMessages.OrderByDescending(message => message.CreatedAt)
                .Select(message => message.Status)
                .FirstOrDefault() ?? string.Empty;

            return new QueueStatusViewModel(protocol, pendingCount, Math.Max(0, sentCount), failedCount, lastStatus);
        }).ToList();
    }

    private void LoadConfigurationFields()
    {
        var protocol = SelectedProtocol;
        var config = _configurations.FirstOrDefault(c => c.Protocol == protocol)
            ?? new InteropEndpointConfiguration { Protocol = protocol };

        EnabledCheckBox.IsChecked = config.IsEnabled;
        EndpointTextBox.Text = config.EndpointUrl;
        ApplicationEntityTextBox.Text = config.ApplicationEntity ?? string.Empty;
        SettingsTextBox.Text = config.SettingsJson ?? string.Empty;
        NotesTextBox.Text = config.Notes ?? string.Empty;
    }

    private void ApplyDefaultTestPayloads()
    {
        switch (SelectedProtocol)
        {
            case InteropProtocols.Hl7V2:
                MessageTypeTextBox.Text = "ADT^A01";
                TestPayloadTextBox.Text = "MSH|^~\\&|ClinicOS|FAC|RECEIVER|FAC|20260101080000||ADT^A01|MSG00001|P|2.5";
                break;
            case InteropProtocols.FhirR4:
                MessageTypeTextBox.Text = "Patient";
                TestPayloadTextBox.Text = "{\"resourceType\":\"Patient\",\"id\":\"test-1\",\"name\":[{\"family\":\"Demo\"}]}";
                break;
            case InteropProtocols.Dicom:
                MessageTypeTextBox.Text = "MR";
                TestPayloadTextBox.Text = "1.2.840.113619.2.55.3.604688492";
                break;
            case InteropProtocols.RestApi:
                MessageTypeTextBox.Text = "POST";
                TestPayloadTextBox.Text = "{}";
                EndpointTextBox.Text = string.IsNullOrWhiteSpace(EndpointTextBox.Text)
                    ? "https://example.org/fhir/Patient"
                    : EndpointTextBox.Text;
                break;
        }
    }

    private async void SaveConfigButton_Click(object sender, RoutedEventArgs e)
    {
        if (_readOnlyModeService.IsReadOnlyMode)
        {
            ShowStatus(ViewStrings.Get("Error_ReadOnlyMode"), isError: true);
            return;
        }

        var userId = OS.Application.Current.UserId;
        if (userId == Guid.Empty)
        {
            ShowStatus(ViewStrings.Get("Error_AccessDenied"), isError: true);
            return;
        }

        try
        {
            var config = new InteropEndpointConfiguration
            {
                Protocol = SelectedProtocol,
                IsEnabled = EnabledCheckBox.IsChecked == true,
                EndpointUrl = EndpointTextBox.Text.Trim(),
                ApplicationEntity = string.IsNullOrWhiteSpace(ApplicationEntityTextBox.Text)
                    ? null
                    : ApplicationEntityTextBox.Text.Trim(),
                SettingsJson = string.IsNullOrWhiteSpace(SettingsTextBox.Text) ? null : SettingsTextBox.Text.Trim(),
                Notes = string.IsNullOrWhiteSpace(NotesTextBox.Text) ? null : NotesTextBox.Text.Trim()
            };

            await _adminService.SaveConfigurationAsync(config, userId);
            _configurations = await _adminService.GetConfigurationsAsync();
            ShowStatus(ViewStrings.Get("Page_Interop_ConfigSaved"));
        }
        catch (Exception ex)
        {
            ShowStatus(ex.Message, isError: true);
        }
    }

    private async void TestButton_Click(object sender, RoutedEventArgs e)
    {
        if (_readOnlyModeService.IsReadOnlyMode)
        {
            ShowStatus(ViewStrings.Get("Error_ReadOnlyMode"), isError: true);
            return;
        }

        var userId = OS.Application.Current.UserId;
        if (userId == Guid.Empty)
        {
            ShowStatus(ViewStrings.Get("Error_AccessDenied"), isError: true);
            return;
        }

        try
        {
            switch (SelectedProtocol)
            {
                case InteropProtocols.Hl7V2:
                {
                    var envelope = await _adminService.TestHl7Async(
                        MessageTypeTextBox.Text.Trim(),
                        TestPayloadTextBox.Text,
                        userId);
                    ShowStatus($"{ViewStrings.Get("Page_Interop_TestOk")}: {envelope.Status}");
                    break;
                }
                case InteropProtocols.FhirR4:
                {
                    var envelope = await _adminService.TestFhirExportAsync(
                        MessageTypeTextBox.Text.Trim(),
                        TestPayloadTextBox.Text,
                        userId);
                    ShowStatus($"{ViewStrings.Get("Page_Interop_TestOk")}: {envelope.MessageType}");
                    break;
                }
                case InteropProtocols.Dicom:
                {
                    var study = await _adminService.TestDicomRegistrationAsync(new DicomStudyReference
                    {
                        StudyInstanceUid = TestPayloadTextBox.Text.Trim(),
                        Modality = MessageTypeTextBox.Text.Trim(),
                        PacsEndpoint = EndpointTextBox.Text.Trim(),
                        PatientId = null
                    }, userId);
                    ShowStatus($"{ViewStrings.Get("Page_Interop_TestOk")}: {study.StudyInstanceUid}");
                    break;
                }
                case InteropProtocols.RestApi:
                {
                    var endpoint = string.IsNullOrWhiteSpace(EndpointTextBox.Text)
                        ? "https://example.org/fhir"
                        : EndpointTextBox.Text.Trim();
                    var result = await _adminService.TestRestCallAsync(
                        endpoint,
                        MessageTypeTextBox.Text.Trim(),
                        TestPayloadTextBox.Text,
                        userId);
                    ShowStatus(result);
                    break;
                }
            }

            await RefreshAsync();
        }
        catch (Exception ex)
        {
            ShowStatus(ex.Message, isError: true);
        }
    }

    private async void RetrySelectedButton_Click(object sender, RoutedEventArgs e)
    {
        if (_readOnlyModeService.IsReadOnlyMode)
        {
            ShowStatus(ViewStrings.Get("Error_ReadOnlyMode"), isError: true);
            return;
        }

        var userId = OS.Application.Current.UserId;
        if (userId == Guid.Empty)
        {
            ShowStatus(ViewStrings.Get("Error_AccessDenied"), isError: true);
            return;
        }

        var selected = MessagesDataGrid.SelectedItem as InteropMessageEnvelope;
        if (selected == null)
        {
            ShowStatus(ViewStrings.Get("Page_Interop_SelectPendingMessage"), isError: true);
            return;
        }

        try
        {
            var result = await _adminService.RetryPendingMessageAsync(selected.Id, userId);
            ShowStatus($"Reintento manual enviado: {result.Protocol} {result.Status}");
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            ShowStatus(ex.Message, isError: true);
        }
    }

    private async void ViewForensicLogButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var protocol = SelectedProtocol;
            var auditLogs = await _adminService.GetForensicErrorLogAsync(protocol, 50);
            if (!auditLogs.Any())
            {
                ShowStatus(ViewStrings.Get("Page_Interop_NoForensicLog"));
                return;
            }

            var builder = new StringBuilder();
            foreach (var log in auditLogs)
            {
                builder.AppendLine($"{log.CreatedAt:yyyy-MM-dd HH:mm:ss} | {log.Action} | {log.EntityType} | User:{log.CreatedBy}");
                if (!string.IsNullOrWhiteSpace(log.NewValues))
                    builder.AppendLine($"  New: {log.NewValues}");
                if (!string.IsNullOrWhiteSpace(log.OldValues))
                    builder.AppendLine($"  Old: {log.OldValues}");
                if (!string.IsNullOrWhiteSpace(log.AdditionalInfo))
                    builder.AppendLine($"  Info: {log.AdditionalInfo}");
                builder.AppendLine();
            }

            MessageBox.Show(builder.ToString(), ViewStrings.Get("Page_Interop_ForensicLogTitle") ?? "Auditoría Forense", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowStatus(ex.Message, isError: true);
        }
    }

    private void ShowStatus(string message, bool isError = false)
    {
        ActionStatusTextBlock.Text = message;
        ActionStatusTextBlock.Foreground = isError
            ? System.Windows.Media.Brushes.IndianRed
            : System.Windows.Media.Brushes.ForestGreen;
    }

    private sealed record QueueStatusViewModel(string Protocol, int PendingCount, int SentCount, int FailedCount, string LastStatus);
}
