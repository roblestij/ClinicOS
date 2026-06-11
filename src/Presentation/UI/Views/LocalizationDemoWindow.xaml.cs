using System.Windows;
using OS.Presentation.UI.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace OS.Presentation.UI.Views;

public partial class LocalizationDemoWindow : Window
{
    public LocalizationDemoWindow()
    {
        InitializeComponent();

        // Inyectar ViewModel desde DI
        var viewModel = App.ServiceProvider.GetRequiredService<LocalizationDemoViewModel>();
        DataContext = viewModel;
    }
}
