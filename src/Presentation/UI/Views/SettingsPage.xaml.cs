using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Presentation.UI.ViewModels;

using OS.Presentation.Localization;

namespace OS.Presentation.UI.Views;

public partial class SettingsPage : Page
{
    public SettingsPage()
    {
        InitializeComponent();
        OS.Presentation.Localization.UiPageLocalizer.LocalizePage(this);
        DataContext = App.ServiceProvider.GetRequiredService<SettingsViewModel>();
        SetLocalizedText();
    }

    private void SetLocalizedText()
    {
        HeaderText.Text = ViewStrings.Get("Page_Settings_Title");
        ComplianceHeader.Text = ViewStrings.Get("Page_Settings_Compliance");
        LegalHeader.Text = ViewStrings.Get("Page_Settings_LegalDocs");
        SystemHeader.Text = ViewStrings.Get("Page_Settings_SystemInfo");
        FrameworkLabel.Text = ViewStrings.Get("Page_Settings_Framework");
        LanguageLabel.Text = ViewStrings.Get("Page_Settings_Language");
        AutoLogoutLabel.Text = ViewStrings.Get("Page_Settings_AutoLogout");
        EncryptionLabel.Text = ViewStrings.Get("Page_Settings_Encryption");
        AuditLabel.Text = ViewStrings.Get("Page_Settings_Audit");
        VersionLabel.Text = ViewStrings.Get("Page_Settings_PrivacyVersion");
        LicenseLabel.Text = ViewStrings.Get("Page_Settings_License");
        FingerprintLabel.Text = ViewStrings.Get("Page_Settings_Fingerprint");
        LicenseReasonLabel.Text = ViewStrings.Get("Page_Settings_LicenseMessage");
        PrivacyButton.Content = ViewStrings.Get("Page_Settings_ViewPrivacy");
        EulaButton.Content = ViewStrings.Get("Page_Settings_ViewEula");
        DisclaimerButton.Content = ViewStrings.Get("Page_Settings_ViewDisclaimer");
        VersionInfo.Text = ViewStrings.Get("Page_Settings_Version");
        BuildInfo.Text = ViewStrings.Get("Page_Settings_Build");
    }

    private void PrivacyButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            vm.ViewPrivacyNoticeCommand.Execute(null);
        }
    }

    private void EulaButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            vm.ViewEulaCommand.Execute(null);
        }
    }

    private void DisclaimerButton_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm)
        {
            vm.ViewDisclaimerCommand.Execute(null);
        }
    }
}
