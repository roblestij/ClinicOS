using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using ClinicOS.Resilience;
using OS.Application.Interfaces;
using OS.Core.Application.Interfaces;
using OS.Domain.Enums;
using OS.Domain.Interfaces;
using OS.Infrastructure;
using OS.Infrastructure.Configuration;
using OS.Infrastructure.Health;
using OS.Presentation.Localization;
using OS.Infrastructure.Data;

namespace OS.Presentation.UI.Views;

public partial class SplashWindow : Window
{
    private readonly DispatcherTimer _timer = new();
    private readonly IReadOnlyModeService _readOnlyModeService;
    private readonly ILicenseService _license_service;
    private readonly ISecondaryNodeAuthenticationService _secondaryNodeAuthenticationService;

    public SplashWindow(
        IReadOnlyModeService readOnlyModeService,
        ILicenseService licenseService,
        ISecondaryNodeAuthenticationService secondaryNodeAuthenticationService)
    {
        InitializeComponent();
        UiPageLocalizer.LocalizeWindow(this);
        SetVersionText();
        LoadSystemAsync();
        _readOnlyModeService = readOnlyModeService;
        _license_service = licenseService;
        _secondaryNodeAuthenticationService = secondaryNodeAuthenticationService;
        Closing += OnWindowClosing;
    }

    private async Task<bool> ImportLicenseAsync()
    {
        var openFileDialog = new OpenFileDialog
        {
            Filter = "License files (*.key)|*.key|All files (*.*)|*.*",
            Title = OS.Presentation.Localization.ViewStrings.Get("Splash_SelectLicense")
        };

        if (openFileDialog.ShowDialog() != true)
            return false;

        var pin = PromptForLicensePin();
        if (pin is null)
            return false;

        try
        {
            var licenseService = App.ServiceProvider.GetRequiredService<ILicenseService>();
            await licenseService.ImportLicenseKeyAsync(openFileDialog.FileName, pin);
            App.ServiceProvider.GetRequiredService<IReadOnlyModeService>().Refresh();
            return licenseService.Current.CanWrite;
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                string.Format(OS.Presentation.Localization.ViewStrings.Get("Splash_LicenseImportError"), ex.Message),
                OS.Presentation.Localization.ViewStrings.Get("Splash_LicenseTitle"),
                MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    private async Task<bool> EnsureLicenseActivatedAsync(ILicenseService licenseService)
    {
        if (licenseService.Current.CanWrite)
            return true;

        if (RequiresActivation(licenseService.Current.Status))
        {
            // Mostrar HWID primero para activación
            var hardwareIdentifier = App.ServiceProvider.GetRequiredService<IHardwareIdentifier>();
            var hwidWindow = new HWIDDisplayWindow(hardwareIdentifier);

            if (hwidWindow.ShowDialog() != true)
                return false;

            // Después de mostrar HWID, permitir importar archivo .key
            var result = MessageBox.Show(
                "Copie el HWID y envíelo al desarrollador para obtener su archivo de licencia .key específico para este equipo.\n\n¿Desea importar el archivo .key ahora?",
                "Licencia requerida",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return false;

            return await ImportLicenseAsync();
        }

        if (licenseService.Current.Status == LicenseStatus.InvalidPin)
        {
            var pin = PromptForLicensePin();
            if (pin is null)
                return false;

            await licenseService.ValidateCurrentMachineAsync(pin);
            App.ServiceProvider.GetRequiredService<IReadOnlyModeService>().Refresh();
            return licenseService.Current.CanWrite;
        }

        MessageBox.Show(
            licenseService.Current.StatusReason,
            "Licencia no activa",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        return false;
    }

    private string? PromptForLicensePin()
    {
        var dialog = new LicensePinDialog(this);
        return dialog.ShowDialog() == true ? dialog.Pin : null;
    }

    private void SetVersionText()
    {
#if CLINICOS && ADMIN_VERSION
            VersionText.Text = "ClinicOS - Admin";
#elif CLINICOS && DEMO_VERSION
            VersionText.Text = "ClinicOS - Demo";
#elif CLINICOS && FULL_VERSION
            VersionText.Text = "ClinicOS - Full Version";
#elif COMMERCEOS && DEMO_VERSION
            VersionText.Text = "CommerceOS - Demo";
#elif COMMERCEOS && FULL_VERSION
            VersionText.Text = "CommerceOS - Full Version";
#else
        VersionText.Text = "SoftwareOS";
#endif

#if LANG_ES
            StatusText.Text = "Inicializando sistema...";
#else
        StatusText.Text = "Initializing system...";
#endif
    }

    private async void LoadSystemAsync()
    {
        try
        {
            await Task.Delay(1500);

            var complianceManager = App.ServiceProvider.GetRequiredService<IComplianceManager>();

#if LANG_ES
                complianceManager.InitializeForRegion(ComplianceRegion.MexicoLfpdppp, OS.Domain.Enums.Language.Spanish);
                StatusText.Text = "Cargando configuración regional...";
#else
            complianceManager.InitializeForRegion(ComplianceRegion.UsaHipaa, OS.Domain.Enums.Language.English);
            StatusText.Text = "Loading regional configuration...";
#endif

            await Task.Delay(1000);

            StatusText.Text = "Validando PostgreSQL embebido...";
            var deploymentModeService = App.ServiceProvider.GetService<IDeploymentModeService>();
            if (deploymentModeService?.IsLan == true)
            {
                StatusText.Text = "Network deployment detected; skipping embedded PostgreSQL validation.";
            }
            else
            {
                var postgresHealthCheck = App.ServiceProvider.GetRequiredService<PostgresStartupHealthCheck>();
                var postgresHealth = await postgresHealthCheck.CheckAsync();
                if (!postgresHealth.IsHealthy)
                {
                    var handler = App.ServiceProvider.GetService<IExceptionDegradationHandler>();
                    handler?.HandleCriticalFailureAsync(
                        new InvalidOperationException(postgresHealth.Message),
                        "PostgreSQL startup health check").GetAwaiter().GetResult();

                    MessageBox.Show(
                        "PostgreSQL portable no pudo iniciar.\n\n" +
                        $"Detalle técnico: {postgresHealth.Message}\n" +
                        $"Ruta validada: {postgresHealth.PostgresPath}\n\n" +
                        "El sistema se mantiene activo en modo solo lectura para permitir revisiones y auditoría.",
                        "Fallo crítico de base de datos",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    StatusText.Text = "El sistema está en modo solo lectura por un fallo en la base de datos.";
                    return;
                }
            }

            await Dispatcher.Invoke(async () =>
            {
                var deploymentModeService = App.ServiceProvider.GetRequiredService<IDeploymentModeService>();
                var licenseService = App.ServiceProvider.GetRequiredService<ILicenseService>();
                var isSecondaryAuthorizedNode = false;

                if (deploymentModeService.IsLan)
                {
                    StatusText.Text = "Validando autorización de nodo en la red...";
                    var authResult = await _secondaryNodeAuthenticationService.AuthenticateNodeAsync();

                    if (!authResult.IsAuthorized)
                    {
                        Dispatcher.Invoke(() =>
                        {
                            var blockedWindow = new NodeBlockedWindow(authResult);
                            blockedWindow.ShowDialog();
                        });
                        System.Windows.Application.Current.Shutdown();
                        return;
                    }

                    if (deploymentModeService.IsUserEdition)
                    {
                        isSecondaryAuthorizedNode = true;
                        StatusText.Text = "Equipo autorizado en el registro de LAN. Continuando como usuario autorizado...";
                    }
                }

                if (!isSecondaryAuthorizedNode && !await EnsureLicenseActivatedAsync(licenseService))
                {
                    var handler = App.ServiceProvider.GetService<IExceptionDegradationHandler>();
                    handler?.HandleCriticalFailureAsync(
                        new InvalidOperationException("Licencia no activa o no disponible."),
                        "License validation").GetAwaiter().GetResult();

                    StatusText.Text = "El sistema está en modo solo lectura por validación de licencia.";
                    return;
                }

#if DEMO_VERSION
                try
                {
                    await App.ServiceProvider.SeedDemoDataAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"No se pudo cargar la semilla demo: {ex.Message}",
                        "Demo",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
#endif

                var dbContext = App.ServiceProvider.GetRequiredService<ClinicDbContext>();
                bool hasUsers = false;
                try
                {
                    hasUsers = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AnyAsync(dbContext.Users);
                }
                catch
                {
                    // If migration pending or issue, will be handled gracefully, but default to hasUsers = false or true depending on preference.
                    // Assume true to let normal errors happen if something is broken.
                    hasUsers = true;
                }

                if (!hasUsers)
                {
                    var welcomeWindow = new WelcomeWindow();
                    welcomeWindow.Show();
                    Close();
                    return;
                }

                var privacyNoticeWindow = new PrivacyNoticeWindow();
                privacyNoticeWindow.Show();
                Close();
            });
        }
        catch (Exception ex)
        {
            var handler = App.ServiceProvider.GetService<IExceptionDegradationHandler>();
            handler?.HandleCriticalFailureAsync(ex, "Splash screen startup").GetAwaiter().GetResult();

            MessageBox.Show($"Error loading system: {ex.Message}", "Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
            StatusText.Text = "El sistema permanece activo en modo solo lectura tras un error de inicio.";
        }
    }

    private static bool RequiresActivation(LicenseStatus status)
    {
        return status is LicenseStatus.Missing or LicenseStatus.InvalidSignature;
    }
    private async void OnWindowClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_readOnlyModeService.RequiresLicense)
            return;

        var license = await _license_service.ValidateCurrentMachineAsync(null);
        if (!license.CanWrite)
        {
            e.Cancel = true;
            MessageBox.Show(
                "Debe registrar una licencia vÃ¡lida y HWID aprobado antes de continuar.",
                "Acceso restringido",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}
