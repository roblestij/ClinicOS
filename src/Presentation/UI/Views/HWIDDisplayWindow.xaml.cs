using System.Windows;
using OS.Domain.Interfaces;

namespace OS.Presentation.UI.Views;

/// <summary>
/// Ventana dedicada para mostrar el HWID del equipo de forma prominente.
/// Se muestra inmediatamente al inicio si no hay licencia válida.
/// </summary>
public partial class HWIDDisplayWindow : Window
{
    private readonly IHardwareIdentifier _hardwareIdentifier;
    private string _hwidHash = string.Empty;

    public HWIDDisplayWindow(IHardwareIdentifier hardwareIdentifier)
    {
        InitializeComponent();
        OS.Presentation.Localization.UiPageLocalizer.LocalizeWindow(this);
        _hardwareIdentifier = hardwareIdentifier ?? throw new ArgumentNullException(nameof(hardwareIdentifier));
        
        LoadHWIDAsync();
    }

    private async void LoadHWIDAsync()
    {
        try
        {
            var hardwareId = await _hardwareIdentifier.GetHardwareIdAsync();
            _hwidHash = hardwareId.CombinedHash;
            HWIDTextBlock.Text = _hwidHash;
        }
        catch (Exception ex)
        {
            HWIDTextBlock.Text = $"Error: {ex.Message}";
            HWIDTextBlock.Foreground = System.Windows.Media.Brushes.Red;
        }
    }

    private void OnCopyClick(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(_hwidHash))
        {
            System.Windows.Clipboard.SetText(_hwidHash);
            CopyButton.Content = "✓ Copiado";
            CopyButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(76, 175, 80));
            
            // Restaurar el texto después de 2 segundos
            var timer = new System.Windows.Threading.DispatcherTimer();
            timer.Interval = TimeSpan.FromSeconds(2);
            timer.Tick += (s, args) =>
            {
                CopyButton.Content = "📋 Copiar HWID";
                CopyButton.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(46, 125, 50));
                timer.Stop();
            };
            timer.Start();
        }
    }

    private void OnContinueClick(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}
