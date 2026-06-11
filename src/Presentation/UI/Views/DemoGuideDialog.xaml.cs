using System.Windows;
using System.Windows.Controls;
using OS.Application.Interfaces;

namespace OS.Presentation.UI.Views;

/// <summary>
/// Diálogo para mostrar visita guiada interactiva.
/// Permite navegar por los pasos y desactivar la visita guiada.
/// </summary>
public partial class DemoGuideDialog : Window
{
    private int _currentStep = 1;
    private int _totalSteps = 5;

    public DemoGuideDialog(string description, string moduleName, string functionName, int currentStep = 1, int totalSteps = 5)
    {
        InitializeComponent();
        OS.Presentation.Localization.UiPageLocalizer.LocalizeWindow(this);
        _currentStep = currentStep;
        _totalSteps = totalSteps;

        // Establecer el contenido
        ModuleNameText.Text = moduleName;
        DescriptionText.Text = description;
        ProgressText.Text = string.Format(OS.Presentation.Localization.ViewStrings.Get("DemoGuide_ProgressStep"), _currentStep, _totalSteps);
        ProgressBar.Value = (double)_currentStep / _totalSteps * 100;

        // Mostrar información de función si está disponible
        if (!string.IsNullOrEmpty(functionName))
        {
            FunctionNameText.Text = functionName;
            FunctionInfoBorder.Visibility = Visibility.Visible;
        }

        // Actualizar botones según el paso actual
        UpdateNavigationButtons();
    }

    private void UpdateNavigationButtons()
    {
        PreviousButton.IsEnabled = _currentStep > 1;

        if (_currentStep >= _totalSteps)
        {
            NextButton.Visibility = Visibility.Collapsed;
            CloseButton.Visibility = Visibility.Visible;
        }
        else
        {
            NextButton.Visibility = Visibility.Visible;
            CloseButton.Visibility = Visibility.Collapsed;
        }
    }

    private void OnPreviousClick(object sender, RoutedEventArgs e)
    {
        if (_currentStep > 1)
        {
            _currentStep--;
            ProgressText.Text = string.Format(OS.Presentation.Localization.ViewStrings.Get("DemoGuide_ProgressStep"), _currentStep, _totalSteps);
            ProgressBar.Value = (double)_currentStep / _totalSteps * 100;
            UpdateNavigationButtons();
        }
    }

    private void OnNextClick(object sender, RoutedEventArgs e)
    {
        if (_currentStep < _totalSteps)
        {
            _currentStep++;
            ProgressText.Text = string.Format(OS.Presentation.Localization.ViewStrings.Get("DemoGuide_ProgressStep"), _currentStep, _totalSteps);
            ProgressBar.Value = (double)_currentStep / _totalSteps * 100;
            UpdateNavigationButtons();
        }
    }

    private void OnSkipClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
