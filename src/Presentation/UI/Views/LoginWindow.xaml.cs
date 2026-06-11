using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.DTOs;
using OS.Application.Interfaces;
using OS.Domain.Enums;
using OS.Infrastructure.Configuration;
using OS.Presentation.Localization;

namespace OS.Presentation.UI.Views;

public partial class LoginWindow : Window
{
    private readonly IAuthService _authService;
    private readonly IComplianceManager _complianceManager;
    private readonly IDeploymentModeService _deploymentModeService;

    public LoginWindow()
    {
        InitializeComponent();
        UiPageLocalizer.LocalizeWindow(this);
        _authService = App.ServiceProvider.GetRequiredService<IAuthService>();
        _complianceManager = App.ServiceProvider.GetRequiredService<IComplianceManager>();
        _deploymentModeService = App.ServiceProvider.GetRequiredService<IDeploymentModeService>();

        UsernameTextBox.PlaceholderText = ViewStrings.Get("Login_UsernamePlaceholder");
        PasswordBox.PlaceholderText = ViewStrings.Get("Login_PasswordPlaceholder");
        ComplianceText.Text = _complianceManager.Settings.Region == ComplianceRegion.MexicoLfpdppp
            ? ViewStrings.Get("Login_Compliance_Lfpdppp")
            : ViewStrings.Get("Login_Compliance_Hipaa");
        ShowDemoBannerIfNeeded();
    }

    private void ShowDemoBannerIfNeeded()
    {
        if (!_deploymentModeService.Capabilities.AllowsWriteOperations)
            DemoWarning.Visibility = Visibility.Visible;
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Visibility = Visibility.Collapsed;
        LoginButton.IsEnabled = false;

        try
        {
            var result = await _authService.LoginAsync(new LoginDto
            {
                Username = UsernameTextBox.Text,
                Password = PasswordBox.Password
            });

            if (result.Success)
            {
                OS.Application.Current.UserId = result.User?.Id ?? Guid.Empty;
                OS.Application.Current.Username = result.User?.Username ?? string.Empty;
                var mainWindow = new MainWindow();
                mainWindow.Show();
                Close();
            }
            else
            {
                ErrorText.Text = result.Error ?? ViewStrings.Get("Login_Error_Invalid");
                ErrorText.Visibility = Visibility.Visible;
            }
        }
        catch (Exception ex)
        {
            ErrorText.Text = string.Format(ViewStrings.Get("Login_Error_Generic"), ex.Message);
            ErrorText.Visibility = Visibility.Visible;
        }
        finally
        {
            LoginButton.IsEnabled = true;
        }
    }
}
