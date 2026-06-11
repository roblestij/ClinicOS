using System.Windows;
using OS.Presentation.Localization;

namespace OS.Presentation.UI.Views;

public partial class LicensePinDialog : Window
{
    public string? Pin { get; private set; }

    public LicensePinDialog(Window? owner)
    {
        Owner = owner;
        InitializeComponent();
        UiPageLocalizer.LocalizeWindow(this);
        PinBox.Focus();
    }

    private void Accept_Click(object sender, RoutedEventArgs e)
    {
        var pin = PinBox.Password;
        if (pin.Length < 6 || pin.Any(c => c < '0' || c > '9'))
        {
            System.Windows.MessageBox.Show(
                ViewStrings.Get("License_Pin_Invalid"),
                ViewStrings.Get("License_Pin_InvalidTitle"),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        Pin = pin;
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
