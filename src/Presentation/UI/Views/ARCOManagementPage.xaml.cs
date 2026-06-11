using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Domain.Entities;

namespace OS.Presentation.UI.Views;

public partial class ARCOManagementPage : Page
{
    private readonly IPrivacyRightsService _privacyRightsService;

    public ARCOManagementPage()
    {
        InitializeComponent();
        _privacyRightsService = App.ServiceProvider.GetRequiredService<IPrivacyRightsService>();
    }

    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
    }

    private async void OpenArcoRequestButton_Click(object sender, RoutedEventArgs e)
    {
        if (!Guid.TryParse(ArcoPatientIdTextBox.Text.Trim(), out var patientId))
        {
            MessageBox.Show("Enter a valid Patient ID.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (RequestTypeCombo.SelectedItem is not ComboBoxItem selectedItem)
        {
            MessageBox.Show("Select a request type.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var requestDescription = string.IsNullOrWhiteSpace(RequestDescriptionTextBox.Text)
            ? "ARCO request created from reception console."
            : RequestDescriptionTextBox.Text.Trim();

        var requestType = selectedItem.Content.ToString() switch
        {
            "Access" => ArcoRequestType.Access,
            "Rectification" => ArcoRequestType.Rectification,
            "Cancellation" => ArcoRequestType.Cancellation,
            "Opposition" => ArcoRequestType.Opposition,
            _ => ArcoRequestType.Access
        };

        try
        {
            var request = await _privacyRightsService.OpenArcoRequestAsync(patientId, requestType);
            request.Description = requestDescription;
            ArcoRequestIdTextBox.Text = request.Id.ToString();
            MessageBox.Show($"ARCO request opened: {request.Id}", "ARCO", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to open ARCO request: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ResolveArcoRequestButton_Click(object sender, RoutedEventArgs e)
    {
        if (!Guid.TryParse(ArcoRequestIdTextBox.Text.Trim(), out var requestId))
        {
            MessageBox.Show("Enter a valid ARCO Request ID.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var notes = ArcoResolutionTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(notes))
        {
            MessageBox.Show("Enter resolution notes.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _privacyRightsService.ResolveArcoRequestAsync(requestId, notes);
            MessageBox.Show("ARCO request resolved.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to resolve ARCO request: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ExportPatientDataButton_Click(object sender, RoutedEventArgs e)
    {
        if (!Guid.TryParse(ArcoPatientIdTextBox.Text.Trim(), out var patientId))
        {
            MessageBox.Show("Enter a valid Patient ID.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var json = await _privacyRightsService.ExportPatientDataAsync(patientId, OS.Application.Current.UserId.ToString());
            Clipboard.SetText(json);
            MessageBox.Show($"Patient data exported to clipboard ({json.Length} chars).", "ARCO", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to export patient data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void RectifyDataButton_Click(object sender, RoutedEventArgs e)
    {
        if (!Guid.TryParse(RectifyPatientIdTextBox.Text.Trim(), out var patientId))
        {
            MessageBox.Show("Enter a valid Patient ID.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var fieldName = RectifyFieldNameTextBox.Text.Trim();
        var newValue = RectifyNewValueTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(fieldName) || string.IsNullOrWhiteSpace(newValue))
        {
            MessageBox.Show("Enter both the field name and the new value.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _privacyRightsService.RectifyPatientDataAsync(patientId, fieldName, newValue, OS.Application.Current.UserId.ToString());
            MessageBox.Show("Patient data rectified.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to rectify patient data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void AnonymizeDataButton_Click(object sender, RoutedEventArgs e)
    {
        if (!Guid.TryParse(AnonymizePatientIdTextBox.Text.Trim(), out var patientId))
        {
            MessageBox.Show("Enter a valid Patient ID.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var reason = AnonymizeReasonTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(reason))
        {
            MessageBox.Show("Enter an anonymization reason.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _privacyRightsService.AnonymizePatientDataAsync(patientId, reason, OS.Application.Current.UserId.ToString());
            MessageBox.Show("Patient data anonymized.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to anonymize patient data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void RecordOppositionButton_Click(object sender, RoutedEventArgs e)
    {
        if (!Guid.TryParse(OppositionPatientIdTextBox.Text.Trim(), out var patientId))
        {
            MessageBox.Show("Enter a valid Patient ID.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var purpose = OppositionPurposeTextBox.Text.Trim();
        var reason = OppositionReasonTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(purpose) || string.IsNullOrWhiteSpace(reason))
        {
            MessageBox.Show("Enter both a purpose and a reason.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            await _privacyRightsService.RecordOppositionAsync(patientId, purpose, reason, OS.Application.Current.UserId);
            MessageBox.Show("Opposition recorded.", "ARCO", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Unable to record opposition: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
