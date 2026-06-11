using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Domain.Entities;

namespace OS.Presentation.UI.Views;

public partial class ClinicalRiskDashboardPage : Page
{
    private readonly IClinicalRiskEngine _riskEngine;
    private readonly IRepository<ClinicalRiskScore> _riskScoreRepository;

    public ClinicalRiskDashboardPage()
    {
        InitializeComponent();
        _riskEngine = App.ServiceProvider.GetRequiredService<IClinicalRiskEngine>();
        _riskScoreRepository = App.ServiceProvider.GetRequiredService<IRepository<ClinicalRiskScore>>();
        LoadHighRiskPatients();
    }

    private async void LoadHighRiskPatients()
    {
        try
        {
            var allScores = await _riskScoreRepository.GetAllAsync();
            var highRiskScores = allScores
                .Where(s => s.RiskLevel == "HIGH")
                .OrderByDescending(s => s.Score)
                .Take(20)
                .ToList();

            HighRiskPatientsGrid.ItemsSource = highRiskScores;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading high risk patients: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void AssessRisk_Click(object sender, RoutedEventArgs e)
    {
        if (!Guid.TryParse(PatientIdTextBox.Text, out var patientId))
        {
            MessageBox.Show("Please enter a valid Patient ID", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        try
        {
            var assessment = await _riskEngine.AssessPatientRiskAsync(patientId);

            CardiovascularRiskText.Text = assessment.CardiovascularRisk;
            CardiovascularRiskText.Foreground = assessment.CardiovascularRisk == "HIGH" ? 
                System.Windows.Media.Brushes.Red : 
                assessment.CardiovascularRisk == "MEDIUM" ? 
                System.Windows.Media.Brushes.Orange : 
                System.Windows.Media.Brushes.Green;

            MetabolicRiskText.Text = assessment.MetabolicRisk;
            MetabolicRiskText.Foreground = assessment.MetabolicRisk == "HIGH" ? 
                System.Windows.Media.Brushes.Red : 
                assessment.MetabolicRisk == "MEDIUM" ? 
                System.Windows.Media.Brushes.Orange : 
                System.Windows.Media.Brushes.Green;

            AbandonmentRiskText.Text = assessment.AbandonmentRisk;
            AbandonmentRiskText.Foreground = assessment.AbandonmentRisk == "HIGH" ? 
                System.Windows.Media.Brushes.Red : 
                assessment.AbandonmentRisk == "MEDIUM" ? 
                System.Windows.Media.Brushes.Orange : 
                System.Windows.Media.Brushes.Green;

            SurgicalRiskText.Text = assessment.SurgicalRisk;
            SurgicalRiskText.Foreground = assessment.SurgicalRisk == "HIGH" ? 
                System.Windows.Media.Brushes.Red : 
                assessment.SurgicalRisk == "MEDIUM" ? 
                System.Windows.Media.Brushes.Orange : 
                System.Windows.Media.Brushes.Green;

            // Load risk factors
            var factorsList = assessment.RiskFactors.Select(kvp => new { Key = kvp.Key, Value = kvp.Value?.ToString() ?? "" }).ToList();
            RiskFactorsGrid.ItemsSource = factorsList;

            LoadHighRiskPatients();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error assessing risk: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
