using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Domain.Entities;

namespace OS.Presentation.UI.Views;

/// <summary>
/// Ventana de Aviso de Privacidad obligatorio (pre-login) según LFPDPPP y COFEPRIS.
/// El usuario debe aceptar antes de poder acceder al sistema.
/// </summary>
public partial class PrivacyNoticeWindow : Window
{
    private readonly IPrivacyRightsService _privacyRightsService;
    private readonly IAuditService _auditService;

    public PrivacyNoticeWindow()
    {
        InitializeComponent();
        OS.Presentation.Localization.UiPageLocalizer.LocalizeWindow(this);

        _privacyRightsService = App.ServiceProvider.GetRequiredService<IPrivacyRightsService>();
        _auditService = App.ServiceProvider.GetRequiredService<IAuditService>();
        
        CheckPreviousAcceptance();
    }

    /// <summary>
    /// Verifica si el usuario ya aceptó el aviso de privacidad anteriormente.
    /// </summary>
    private async void CheckPreviousAcceptance()
    {
        try
        {
            // Verificar si existe un consentimiento previo para el sistema
            var consentRecords = await _auditService.GetAuditLogsAsync("PrivacyNoticeAcceptance");
            
            if (consentRecords.Any())
            {
                var loginWindow = new LoginWindow();
                loginWindow.Show();
                Close();
            }
        }
        catch
        {
            // Fail silently and prompt user to accept.
        }
    }

    private void AcceptCheckBox_Checked(object sender, RoutedEventArgs e)
    {
        AcceptButton.IsEnabled = true;
    }

    private void AcceptCheckBox_Unchecked(object sender, RoutedEventArgs e)
    {
        AcceptButton.IsEnabled = false;
    }

    private async void AcceptButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            // Registrar el consentimiento en el sistema
            await _privacyRightsService.RecordConsentAsync(
                Guid.Empty, // System as subject
                "PrivacyNoticeAcceptance",
                Guid.Empty); // System acceptance

            // Registrar en audit log
            await _auditService.LogAsync(
                "PRIVACY_ACCEPTED",
                "PrivacyNotice",
                null,
                null,
                "User accepted privacy notice at login");

            // Mostrar ventana de login
            var loginWindow = new LoginWindow();
            loginWindow.Show();
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Error al registrar el consentimiento: {ex.Message}",
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void DeclineButton_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(
            "Para usar ClinicOS, es necesario aceptar el Aviso de Privacidad.\n\n" +
            "Si declina, no podrá acceder al sistema.\n\n" +
            "¿Desea salir?",
            "Aviso de Privacidad",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result == MessageBoxResult.Yes)
        {
            System.Windows.Application.Current.Shutdown();
        }
    }
}
