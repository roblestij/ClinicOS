using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.DTOs;
using OS.Application.Interfaces;
using OS.Domain.Interfaces;
using OS.Presentation.Localization;

namespace OS.Presentation.UI.Views;

public partial class WelcomeWindow : Window
{
    private readonly IUserRegistrationService _registrationService;
    private readonly IAuthorizedPersonnelService _authorizedPersonnelService;
    private readonly IReadOnlyModeService _readOnlyModeService;
    private readonly ILicenseService _license_service;

    public WelcomeWindow()
    {
        InitializeComponent();
        UiPageLocalizer.LocalizeWindow(this);
        
        _registrationService = App.ServiceProvider.GetRequiredService<IUserRegistrationService>();
        _authorizedPersonnelService = App.ServiceProvider.GetRequiredService<IAuthorizedPersonnelService>();
        _readOnlyModeService = App.ServiceProvider.GetRequiredService<IReadOnlyModeService>();
        _license_service = App.ServiceProvider.GetRequiredService<ILicenseService>();
        Closing += OnWindowClosing;

        BrandText.Text = ViewStrings.Get("Welcome_Brand");
        SubtitleText.Text = ViewStrings.Get("Welcome_Subtitle");
        RegisterTitleText.Text = ViewStrings.Get("Welcome_RegisterTitle");
        FullNameLabel.Text = ViewStrings.Get("Welcome_FullName");
        UsernameLabel.Text = ViewStrings.Get("Welcome_Username");
        EmailLabel.Text = ViewStrings.Get("Welcome_Email");
        PasswordLabel.Text = ViewStrings.Get("Welcome_Password");
        ConfirmPasswordLabel.Text = ViewStrings.Get("Welcome_ConfirmPassword");
        RegisterButton.Content = ViewStrings.Get("Welcome_RegisterButton");
        Title = ViewStrings.Get("Welcome_WindowTitle");
    }

    private async void RegisterButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Visibility = Visibility.Collapsed;
        RegisterButton.IsEnabled = false;

        try
        {
            var dto = new CreateUserRegistrationDto
            {
                FullName = FullNameTextBox.Text,
                Username = UsernameTextBox.Text,
                Email = EmailTextBox.Text,
                Password = PasswordBox.Password,
                ConfirmPassword = ConfirmPasswordBox.Password,
                Role = "ADMIN"
            };

            var result = await _registrationService.RegisterUserAsync(dto);

            if (result != null && result.Success && result.User != null)
            {
                // Configurar al primer admin en AuthorizedPersonnel
                await _authorizedPersonnelService.ConfigureInitialPersonnelAsync(result.User.Id);

                // Continuar flujo: Mostrar aviso de privacidad o login
                var privacyNoticeWindow = new PrivacyNoticeWindow();
                privacyNoticeWindow.Show();
                Close();
            }
            else
            {
                ErrorText.Text = result?.Error ?? "Error desconocido al registrar el usuario.";
                ErrorText.Visibility = Visibility.Visible;
            }
        }
        catch (Exception ex)
        {
            ErrorText.Text = $"Excepción: {ex.Message}";
            ErrorText.Visibility = Visibility.Visible;
        }
        finally
        {
            RegisterButton.IsEnabled = true;
        }
    }
    private async void OnWindowClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_readOnlyModeService.RequiresLicense)
            return;

        var license = await _license_service.ValidateCurrentMachineAsync(null);
        if (!license.CanWrite)
        {
            e.Cancel = true;
            MessageBox.Show(
                "Debe registrar una licencia vÃ¡lida y HWID aprobado antes de continuar.",
                "Acceso restringido",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}
