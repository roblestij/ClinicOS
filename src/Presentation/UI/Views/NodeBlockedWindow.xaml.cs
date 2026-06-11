using System.Windows;
using OS.Core.Application.Interfaces;
using OS.Domain.Entities;

namespace OS.Presentation.UI.Views;

public partial class NodeBlockedWindow : Window
{
    public NodeBlockedWindow(NodeAuthenticationResult authResult)
    {
        InitializeComponent();

        MessageText.Text = authResult.DenialReason ?? "Este equipo no está autorizado para iniciar en esta red.";
        HwidText.Text = $"HWID: {authResult.MachineFingerprintHash}";
    }

    private void ExitButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
        System.Windows.Application.Current.Shutdown();
    }
}
