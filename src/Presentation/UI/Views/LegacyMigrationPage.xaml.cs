using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using OS.Application.Interfaces;
using OS.Presentation.Localization;

namespace OS.Presentation.UI.Views;

public partial class LegacyMigrationPage : Page
{
    private enum MigrationSourceKind
    {
        Csv,
        Excel,
        PostgreSql,
        SqlServer,
        MySql
    }

    private readonly IDataImportService _importService;
    private readonly IMigrationProfileCatalog _profileCatalog;
    private readonly IMigrationTraceabilityService _traceability;

    public LegacyMigrationPage()
    {
        InitializeComponent();
        UiPageLocalizer.LocalizePage(this);
        _importService = App.ServiceProvider.GetRequiredService<IDataImportService>();
        _profileCatalog = App.ServiceProvider.GetRequiredService<IMigrationProfileCatalog>();
        _traceability = App.ServiceProvider.GetRequiredService<IMigrationTraceabilityService>();
        InitializeSourceTypeOptions();
        InitializeEntityTypeOptions();
        RefreshMigrationProfiles();
    }

    private void InitializeSourceTypeOptions()
    {
        SourceTypeComboBox.ItemsSource = new[]
        {
            ViewStrings.Get("Migration_Source_Csv"),
            ViewStrings.Get("Migration_Source_Excel"),
            ViewStrings.Get("Migration_Source_PostgreSQL"),
            ViewStrings.Get("Migration_Source_SqlServer"),
            ViewStrings.Get("Migration_Source_MySQL")
        };
        SourceTypeComboBox.SelectedIndex = 0;
    }

    private void InitializeEntityTypeOptions()
    {
        EntityTypeComboBox.ItemsSource = Enum.GetValues<ImportEntityType>()
            .Select(e => ViewStrings.Get($"ImportEntity_{e}"))
            .ToList();
        EntityTypeComboBox.SelectedIndex = 0;
    }

    private MigrationSourceKind SelectedSource =>
        (MigrationSourceKind)(SourceTypeComboBox.SelectedIndex < 0 ? 0 : SourceTypeComboBox.SelectedIndex);

    private void SourceTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var isFileSource = SelectedSource is MigrationSourceKind.Csv or MigrationSourceKind.Excel;

        FilePathLabel.Visibility = isFileSource ? Visibility.Visible : Visibility.Collapsed;
        SourcePathTextBox.Visibility = isFileSource ? Visibility.Visible : Visibility.Collapsed;
        BrowseButton.Visibility = isFileSource ? Visibility.Visible : Visibility.Collapsed;

        ConnectionStringLabel.Visibility = isFileSource ? Visibility.Collapsed : Visibility.Visible;
        ConnectionStringTextBox.Visibility = isFileSource ? Visibility.Collapsed : Visibility.Visible;

        RefreshMigrationProfiles();
        SummaryTextBlock.Text = ViewStrings.Get("Page_Migration_Ready");
        ResultTextBox.Clear();
    }

    private void EntityTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        RefreshMigrationProfiles();

    private void RefreshMigrationProfiles()
    {
        var isDatabaseSource = SelectedSource is MigrationSourceKind.PostgreSql
            or MigrationSourceKind.SqlServer
            or MigrationSourceKind.MySql;

        ProfileLabel.Visibility = isDatabaseSource ? Visibility.Visible : Visibility.Collapsed;
        ProfileComboBox.Visibility = isDatabaseSource ? Visibility.Visible : Visibility.Collapsed;
        if (!isDatabaseSource)
            return;

        var profiles = _profileCatalog.GetProfiles(GetSelectedEntityType());
        ProfileComboBox.ItemsSource = profiles;
        ProfileComboBox.SelectedValue = profiles.FirstOrDefault()?.Id;
    }

    private ImportConfiguration CreateConfiguration() => new()
    {
        EntityType = GetSelectedEntityType(),
        ValidateBeforeImport = true,
        EncryptSensitiveData = true,
        ArchiveSourceArtifact = true,
        UserId = OS.Application.Current.UserId == Guid.Empty ? Guid.NewGuid() : OS.Application.Current.UserId,
        MigrationProfileId = ProfileComboBox.SelectedValue as string
            ?? (ProfileComboBox.SelectedItem as MigrationProfileDescriptor)?.Id
    };

    private void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        var fileDialog = new OpenFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv|Excel files (*.xlsx;*.xls)|*.xlsx;*.xls|All files (*.*)|*.*",
            Title = ViewStrings.Get("Migration_SelectFile_Title")
        };

        if (fileDialog.ShowDialog() == true)
            SourcePathTextBox.Text = fileDialog.FileName;
    }

    private ImportEntityType GetSelectedEntityType()
    {
        var index = EntityTypeComboBox.SelectedIndex;
        if (index < 0)
            return ImportEntityType.Patients;

        return Enum.GetValues<ImportEntityType>()[index];
    }

    private async void ValidateButton_Click(object sender, RoutedEventArgs e)
    {
        ResultTextBox.Clear();
        SummaryTextBlock.Text = ViewStrings.Get("Migration_Validating");

        try
        {
            var configuration = CreateConfiguration();

            switch (SelectedSource)
            {
                case MigrationSourceKind.Csv:
                    if (!File.Exists(SourcePathTextBox.Text))
                    {
                        System.Windows.MessageBox.Show(
                            ViewStrings.Get("Migration_Error_SelectCsv"),
                            ViewStrings.Get("Migration_Validation_Title"),
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    var validation = await _importService.ValidateImportFileAsync(SourcePathTextBox.Text, configuration);
                    SummaryTextBlock.Text = validation.IsValid
                        ? ViewStrings.Get("Migration_Validation_Success")
                        : ViewStrings.Get("Migration_Validation_Failed");
                    ResultTextBox.Text = string.Join(
                        Environment.NewLine,
                        validation.Errors.Select(err =>
                            string.Format(ViewStrings.Get("Migration_Row_Error"), err.RowNumber, err.ErrorMessage)));
                    if (!validation.IsValid)
                    {
                        ResultTextBox.Text += Environment.NewLine + string.Format(
                            ViewStrings.Get("Migration_Invalid_Records"),
                            validation.InvalidRecords,
                            validation.ValidRecords);
                    }
                    break;

                case MigrationSourceKind.Excel:
                    if (!File.Exists(SourcePathTextBox.Text))
                    {
                        System.Windows.MessageBox.Show(
                            ViewStrings.Get("Migration_Error_SelectExcel"),
                            ViewStrings.Get("Migration_Validation_Title"),
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    var excelValidation = await _importService.ValidateImportFileAsync(SourcePathTextBox.Text, configuration);
                    SummaryTextBlock.Text = excelValidation.IsValid
                        ? ViewStrings.Get("Migration_Validation_Success")
                        : ViewStrings.Get("Migration_Validation_Failed");
                    ResultTextBox.Text = string.Join(
                        Environment.NewLine,
                        excelValidation.Errors.Select(err =>
                            string.Format(ViewStrings.Get("Migration_Row_Error"), err.RowNumber, err.ErrorMessage)));
                    break;

                case MigrationSourceKind.PostgreSql:
                case MigrationSourceKind.SqlServer:
                case MigrationSourceKind.MySql:
                {
                    var connectionString = ConnectionStringTextBox.Text.Trim();
                    if (string.IsNullOrWhiteSpace(connectionString))
                    {
                        System.Windows.MessageBox.Show(
                            ViewStrings.Get("Migration_Error_Connection"),
                            ViewStrings.Get("Migration_Validation_Title"),
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    var dbValidation = await _importService.ValidateDatabaseConnectionAsync(
                        MapDatabaseSourceKind(SelectedSource),
                        connectionString);
                    SummaryTextBlock.Text = dbValidation.IsValid
                        ? ViewStrings.Get("Migration_Db_Validation_Complete")
                        : ViewStrings.Get("Migration_Validation_Failed");
                    ResultTextBox.Text = dbValidation.IsValid
                        ? string.Format(ViewStrings.Get("Migration_Db_Validation_Detail"), SourceTypeComboBox.SelectedItem)
                        : string.Join(Environment.NewLine, dbValidation.Errors.Select(e => e.ErrorMessage));
                    break;
                }
                default:
                    throw new InvalidOperationException("Unsupported source type");
            }
        }
        catch (Exception ex)
        {
            SummaryTextBlock.Text = ViewStrings.Get("Migration_Validation_Failed");
            ResultTextBox.Text = ex.Message;
        }
    }

    private async void ImportButton_Click(object sender, RoutedEventArgs e)
    {
        ResultTextBox.Clear();
        SummaryTextBlock.Text = ViewStrings.Get("Migration_Importing");

        try
        {
            var configuration = CreateConfiguration();

            ImportResult result;
            switch (SelectedSource)
            {
                case MigrationSourceKind.Csv:
                    if (!File.Exists(SourcePathTextBox.Text))
                    {
                        System.Windows.MessageBox.Show(
                            ViewStrings.Get("Migration_Error_SelectCsv"),
                            ViewStrings.Get("Migration_Validation_Title"),
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    result = await _importService.ImportFromCsvAsync(SourcePathTextBox.Text, configuration);
                    break;

                case MigrationSourceKind.Excel:
                    if (!File.Exists(SourcePathTextBox.Text))
                    {
                        System.Windows.MessageBox.Show(
                            ViewStrings.Get("Migration_Error_SelectExcel"),
                            ViewStrings.Get("Migration_Validation_Title"),
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    result = await _importService.ImportFromExcelAsync(SourcePathTextBox.Text, configuration);
                    break;

                default:
                    var connectionString = ConnectionStringTextBox.Text.Trim();
                    if (string.IsNullOrWhiteSpace(connectionString))
                    {
                        System.Windows.MessageBox.Show(
                            ViewStrings.Get("Migration_Error_Connection"),
                            ViewStrings.Get("Migration_Validation_Title"),
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    result = SelectedSource switch
                    {
                        MigrationSourceKind.PostgreSql => await _importService.ImportFromPostgreSqlAsync(connectionString, configuration),
                        MigrationSourceKind.SqlServer => await _importService.ImportFromSqlServerAsync(connectionString, configuration),
                        MigrationSourceKind.MySql => await _importService.ImportFromMySqlAsync(connectionString, configuration),
                        _ => throw new InvalidOperationException("Unsupported source type")
                    };
                    break;
            }

            SummaryTextBlock.Text = result.Success
                ? ViewStrings.Get("Migration_Import_Success")
                : ViewStrings.Get("Migration_Import_WithErrors");
            ResultTextBox.Text = string.Format(
                ViewStrings.Get("Migration_Import_Result"),
                result.Success,
                result.TotalRecords,
                result.ImportedRecords,
                result.SkippedRecords,
                result.FailedRecords);
            if (result.Warnings.Any())
                ResultTextBox.Text += "Warnings:\n" + string.Join(Environment.NewLine, result.Warnings) + "\n";
            if (result.Errors.Any())
                ResultTextBox.Text += "Errors:\n" + string.Join(Environment.NewLine, result.Errors);
            if (!string.IsNullOrWhiteSpace(result.SourceIntegrityHash))
            {
                ResultTextBox.Text += Environment.NewLine + string.Format(
                    ViewStrings.Get("Migration_Integrity_Hash"),
                    result.SourceIntegrityHash);
            }

            if (result.JobId.HasValue)
            {
                ResultTextBox.Text += Environment.NewLine + string.Format(
                    ViewStrings.Get("Migration_Job_Id"),
                    result.JobId);
            }

            var recentJobs = await _traceability.GetRecentJobsAsync(5);
            if (recentJobs.Count > 0)
            {
                ResultTextBox.Text += Environment.NewLine + ViewStrings.Get("Migration_Recent_Jobs") + Environment.NewLine;
                ResultTextBox.Text += string.Join(
                    Environment.NewLine,
                    recentJobs.Select(j =>
                        $"{j.StartedAtUtc:G} | {j.SourceKind} | {j.Status} | {j.ImportedRecords}/{j.TotalRecords}"));
            }
        }
        catch (Exception ex)
        {
            SummaryTextBlock.Text = ViewStrings.Get("Migration_Import_Failed");
            ResultTextBox.Text = ex.Message;
        }
    }

    private static MigrationDatabaseSourceKind MapDatabaseSourceKind(MigrationSourceKind source) =>
        source switch
        {
            MigrationSourceKind.SqlServer => MigrationDatabaseSourceKind.SqlServer,
            MigrationSourceKind.MySql => MigrationDatabaseSourceKind.MySql,
            _ => MigrationDatabaseSourceKind.PostgreSql
        };
}
