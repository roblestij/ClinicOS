using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Infrastructure.Configuration;
using OS.Infrastructure.Security;
using OS.Presentation.Localization;
using OS.Presentation.UI.Navigation;
using OS.Presentation.UI.Services;
using OS.Presentation.UI.ViewModels;
using Wpf.Ui.Controls;

namespace OS.Presentation.UI.Views;

public partial class MainWindow
{
    private readonly IAuthService _authService;
    private readonly IReadOnlyModeService _readOnlyModeService;
    private readonly IDeploymentModeService _deploymentModeService;
    private readonly INavigationEditionGate _navigationGate;
    private readonly IRbacNavigationMiddleware _rbacNavigation;
    private readonly ILocalizationService _localization;
    private readonly RoleBasedUIViewModel _roleUi;
    private bool _navigationInitialized;

    public MainWindow()
    {
        InitializeComponent();
        UiPageLocalizer.LocalizeWindow(this);
        PrivacyShieldHost.Content = new PrivacyShieldView();
        _authService = App.ServiceProvider.GetRequiredService<IAuthService>();
        _readOnlyModeService = App.ServiceProvider.GetRequiredService<IReadOnlyModeService>();
        _deploymentModeService = App.ServiceProvider.GetRequiredService<IDeploymentModeService>();
        _navigationGate = App.ServiceProvider.GetRequiredService<INavigationEditionGate>();
        _rbacNavigation = App.ServiceProvider.GetRequiredService<IRbacNavigationMiddleware>();
        _localization = App.ServiceProvider.GetRequiredService<ILocalizationService>();
        _roleUi = App.ServiceProvider.GetRequiredService<RoleBasedUIViewModel>();
        DataContext = _roleUi;

        NavigationView.SelectionChanged += NavigationView_SelectionChanged;
        ContentFrame.Navigated += ContentFrame_Navigated;
        Loaded += MainWindow_Loaded;
        ApplyNavigationLocalization();
        ApplyReadOnlyMode();
        ShowDemoBannerIfNeeded();
        StartSessionMonitor();
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        if (_navigationInitialized)
            return;

        _navigationInitialized = true;
        _roleUi.CurrentUserId = OS.Application.Current.UserId;
        await _roleUi.RefreshAllVisibilityAsync();
        await ApplyNavigationAccessAsync();
        await NavigateToPageAsync("Dashboard");
    }

    private void ContentFrame_Navigated(object sender, NavigationEventArgs e)
    {
        ApplyReadOnlyMode();
    }

    private void ApplyReadOnlyMode()
    {
        if (!_readOnlyModeService.IsReadOnlyMode)
            return;

        ReadOnlyBanner.Visibility = Visibility.Visible;
        var baseText = _localization.GetString("Banner_ReadOnly");
        ReadOnlyBannerText.Text = string.IsNullOrWhiteSpace(_readOnlyModeService.Reason)
            ? baseText
            : $"{baseText}. {_readOnlyModeService.Reason}";
        ReadOnlyUiGuard.Apply(this, _readOnlyModeService);
    }

    private void ShowDemoBannerIfNeeded()
    {
        if (!_deploymentModeService.Capabilities.AllowsWriteOperations)
            DemoBanner.Visibility = Visibility.Visible;
    }

    private void ApplyNavigationLocalization()
    {
        TitleBar.Title = _localization.GetString("App_Title");
        Title = TitleBar.Title;

        ApplyMenuItems(NavigationView.MenuItems);
        ApplyMenuItems(NavigationView.FooterMenuItems);
    }

    private void ApplyMenuItems(object items)
    {
        if (items is not System.Collections.IEnumerable enumerable)
            return;

        foreach (var item in enumerable)
        {
            if (item is not NavigationViewItem navItem)
                continue;

            var tag = navItem.Tag?.ToString() ?? string.Empty;
            if (!_navigationGate.CanNavigate(tag))
            {
                navItem.Visibility = Visibility.Collapsed;
                continue;
            }

            navItem.Content = tag switch
            {
                "Dashboard" => _localization.GetString("Menu_Dashboard"),
                "Patients" => _localization.GetString("Menu_Patients"),
                "Appointments" => _localization.GetString("Menu_Appointments"),
                "Reception" => _localization.GetString("Menu_Reception") ?? "Reception",
                "MedicalRecords" => _localization.GetString("Menu_MedicalRecords"),
                "LabOrders" => _localization.GetString("Menu_LabOrders"),
                "ImagingOrders" => _localization.GetString("Menu_ImagingOrders"),
                "CashierBilling" => _localization.GetString("Menu_CashierBilling") ?? "Caja",
                "AuditTrail" => _localization.GetString("Menu_AuditTrail") ?? "Audit Trail",
                "ARCOManagement" => _localization.GetString("Menu_ARCOManagement") ?? "ARCO Management",
                "Reports" => _localization.GetString("Menu_Reports"),
                "AuthorizedPersonnel" => _localization.GetString("Menu_AuthorizedPersonnel"),
                "DeviceManagement" => _localization.GetString("Menu_DeviceManagement"),
                "LegacyMigration" => _localization.GetString("Menu_LegacyMigration"),
                "InteroperabilityAdmin" => _localization.GetString("Menu_Interoperability"),
                "ClinicalEncounter" => _localization.GetString("Menu_ClinicalEncounter"),
                "SpecialtyProfiles" => _localization.GetString("Menu_SpecialtyProfiles"),
                "ClinicalTemplates" => _localization.GetString("Menu_ClinicalTemplates"),
                "SurgicalScheduling" => _localization.GetString("Menu_Surgery"),
                "SpecialtyMarketplace" => _localization.GetString("Menu_SpecialtyMarketplace"),
                "ClinicalRiskDashboard" => _localization.GetString("Menu_ClinicalRiskDashboard"),
                "OutcomeTracking" => _localization.GetString("Menu_OutcomeTracking"),
                "ExecutiveDashboard" => _localization.GetString("Menu_ExecutiveDashboard"),
                "PatientChart" => _localization.GetString("Menu_PatientChart"),
                "Pharmacy" => "Farmacia",
                "Settings" => _localization.GetString("Menu_Settings"),
                "Logout" => _localization.GetString("Menu_Logout"),
                _ => tag
            };
        }
    }

    private async void NavigationView_SelectionChanged(NavigationView sender, RoutedEventArgs args)
    {
        if (sender.SelectedItem is NavigationViewItem item)
            await NavigateToPageAsync(item.Tag?.ToString() ?? "Dashboard");
    }

    private async Task ApplyNavigationAccessAsync()
    {
        await ApplyNavigationAccessAsync(NavigationView.MenuItems);
        await ApplyNavigationAccessAsync(NavigationView.FooterMenuItems);
    }

    private async Task ApplyNavigationAccessAsync(object items)
    {
        if (items is not System.Collections.IEnumerable enumerable)
            return;

        foreach (var item in enumerable)
        {
            if (item is not NavigationViewItem navItem)
                continue;

            var tag = navItem.Tag?.ToString() ?? string.Empty;
            if (navItem.Visibility == Visibility.Visible && !await CanNavigateByPolicyAsync(tag, logDenied: false))
                navItem.Visibility = Visibility.Collapsed;
        }
    }

    private async Task<bool> CanNavigateByPolicyAsync(string pageName, bool logDenied)
    {
        if (!_navigationGate.CanNavigate(pageName))
        {
            return false;
        }

        if (NavigationTargetAccess.IsAlwaysAllowed(pageName))
            return true;

        if (!NavigationTargetAccess.TryGetRequiredAccess(pageName, out var module, out var level))
            return false;

        var currentUserId = OS.Application.Current.UserId;
        if (currentUserId == Guid.Empty)
            return false;

        var allowed = await _rbacNavigation.CanNavigateAsync(currentUserId, module, level);
        if (!allowed && logDenied)
            await _rbacNavigation.LogDeniedNavigationAsync(currentUserId, module, level);

        return allowed;
    }

    private async Task NavigateToPageAsync(string pageName)
    {
        if (!await CanNavigateByPolicyAsync(pageName, logDenied: true))
        {
            System.Windows.MessageBox.Show(
                _localization.GetString("Error_AccessDenied"),
                _localization.GetString("App_Title"),
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Warning);
            return;
        }

        Page? page = pageName switch
        {
            "Dashboard" => new DashboardPage(),
            "Patients" => new PatientsPage(),
            "Appointments" => new AppointmentsPage(),
            "Reception" => new ReceptionPage(),
            "MedicalRecords" => new MedicalRecordsPage(),
            "LabOrders" => new LabOrdersPage(),
            "ImagingOrders" => new ImagingOrdersPage(),
            "Reports" => new ReportsPage(),
            "Products" => new ProductsPage(),
            "Settings" => new SettingsPage(),
            "AuthorizedPersonnel" => new AuthorizedPersonnelPage(),
            "DeviceManagement" => new DeviceManagementPage(),
            "LegacyMigration" => new LegacyMigrationPage(),
            "InteroperabilityAdmin" => new InteroperabilityAdminPage(),
            "AuditTrail" => new AuditTrailPage(),
            "ARCOManagement" => new ARCOManagementPage(),
            "CashierBilling" => new CashierBillingPage(),
            "ClinicalEncounter" => new ClinicalEncounterPage(),
            "SurgicalScheduling" => new SurgicalSchedulingPage(),
            "SpecialtyProfiles" => new SpecialtyProfilesPage(),
            "ClinicalTemplates" => new ClinicalTemplatesPage(),
            "SpecialtyMarketplace" => new SpecialtyMarketplacePage(),
            "ClinicalRiskDashboard" => new ClinicalRiskDashboardPage(),
            "OutcomeTracking" => new OutcomeTrackingPage(),
            "ExecutiveDashboard" => new ExecutiveDashboardPage(),
            "PatientChart" => new PatientChartPage(),
            "Pharmacy" => new PharmacyPage(),
            "Logout" => null,
            _ => null
        };

        if (pageName == "Logout")
        {
            Logout();
            return;
        }

        if (page != null)
        {
            ContentFrame.Navigate(page);
            return;
        }

        System.Windows.MessageBox.Show(
            string.Format(_localization.GetString("Error_NavigationTargetMissing"), pageName),
            _localization.GetString("App_Title"),
            System.Windows.MessageBoxButton.OK,
            System.Windows.MessageBoxImage.Warning);
    }

    private async void Logout()
    {
        await _authService.LogoutAsync();
        OS.Application.Current.UserId = Guid.Empty;
        OS.Application.Current.Username = string.Empty;
        var loginWindow = new LoginWindow();
        loginWindow.Show();
        Close();
    }

    private void StartSessionMonitor()
    {
        var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        timer.Tick += async (_, _) =>
        {
            if (await _authService.CheckSessionTimeoutAsync())
            {
                System.Windows.MessageBox.Show(
                    _localization.GetString("Session_Expired"),
                    _localization.GetString("Session_Expired_Title"),
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information);
                Logout();
            }
        };
        timer.Start();
    }
}
