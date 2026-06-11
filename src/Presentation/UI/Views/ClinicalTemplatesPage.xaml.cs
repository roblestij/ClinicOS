using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;

namespace OS.Presentation.UI.Views;

/// <summary>
/// Página para gestión de plantillas clínicas.
/// </summary>
public partial class ClinicalTemplatesPage : Page
{
    private readonly ISpecialtyService _specialtyService;

    public ClinicalTemplatesPage()
    {
        InitializeComponent();
        _specialtyService = App.ServiceProvider.GetRequiredService<ISpecialtyService>();
    }

    private void Page_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        try
        {
            // Funcionalidad básica temporal
            var list = new System.Collections.Generic.List<string>();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(ex.Message);
        }
    }
}
