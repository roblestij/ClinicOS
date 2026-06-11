using System.Linq;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Presentation.Localization;
using OS.Presentation.UI.ViewModels;
using Serilog;

namespace OS.Presentation.UI.Views;

public partial class DashboardPage : Page
{
    public DashboardPage()
    {
        InitializeComponent();
        DataContext = App.ServiceProvider.GetRequiredService<DashboardViewModel>();
        UiPageLocalizer.LocalizePage(this);
        LoadData();
    }

    private void RecentAlertsGrid_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (RecentAlertsGrid.Columns.Count < 4)
            return;

        RecentAlertsGrid.Columns[0].Header = ViewStrings.Get("Col_Created");
        RecentAlertsGrid.Columns[1].Header = ViewStrings.Get("Col_Type");
        RecentAlertsGrid.Columns[2].Header = ViewStrings.Get("Col_Status");
        RecentAlertsGrid.Columns[3].Header = ViewStrings.Get("Col_Message");
    }

    private async void LoadData()
    {
        try
        {
            var dashboardService = App.ServiceProvider.GetRequiredService<IClinicalDashboardService>();
            var summary = await dashboardService.GetDashboardSummaryAsync();

            HighRiskValue.Text = summary.HighRiskPatients.ToString();
            PendingFollowUpsValue.Text = summary.PendingFollowUps.ToString();
            ActiveAlertsValue.Text = summary.ActiveAlerts.ToString();
            NoControlValue.Text = summary.PatientsWithoutControl.ToString();

            RecentAlertsGrid.ItemsSource = await dashboardService.GetRecentAlertsAsync(20);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Error loading dashboard");
        }
    }
}
