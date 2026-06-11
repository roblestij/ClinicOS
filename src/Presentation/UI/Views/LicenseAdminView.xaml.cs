using OS.Presentation.UI.ViewModels;

namespace OS.Presentation.UI.Views;

/// <summary>
/// Vista para el módulo de administración de licencias.
/// </summary>
public partial class LicenseAdminView : System.Windows.Window
{
    private readonly LicenseAdminViewModel _viewModel;

    public LicenseAdminView(LicenseAdminViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        
        Loaded += async (s, e) => await _viewModel.LoadDataCommand.ExecuteAsync(null);
    }
}
