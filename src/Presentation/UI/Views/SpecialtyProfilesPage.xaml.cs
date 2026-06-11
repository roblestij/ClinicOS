using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;

namespace OS.Presentation.UI.Views;

/// <summary>
/// Página para gestión de perfiles de especialidades.
/// </summary>
public partial class SpecialtyProfilesPage : Page
{
    private readonly ISpecialtyService _specialtyService;

    public SpecialtyProfilesPage()
    {
        InitializeComponent();
        _specialtyService = App.ServiceProvider.GetRequiredService<ISpecialtyService>();
    }

    private void Page_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        try
        {
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"Error al cargar perfiles de especialidades: {ex.Message}",
                "Error",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
    }
}
