using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using AutoMapper;
using ClinicOS.Resilience;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using OS.Application.DTOs;
using OS.Application.Interfaces;
using OS.Core.Application.Interfaces;
using AppAuditService = OS.Application.Interfaces.IAuditService;
using OS.Application.Mappings;
using OS.Application.Services;
using OS.Application.Validators;
using OS.Domain.Enums;
using OS.Domain.Interfaces;
using OS.Infrastructure;
using OS.Infrastructure.Configuration;
using OS.Infrastructure.Compliance;
using OS.Infrastructure.Data;
using OS.Presentation.ExceptionHandling;
using OS.Presentation.Services;
using OS.Presentation.UI.Navigation;
using OS.Presentation.UI.Services;
using OS.Infrastructure.Services;
using OS.Presentation.UI.ViewModels;
using OS.Presentation.UI.Views;
using OS.Presentation.Localization;
using Serilog;

namespace OS.Presentation;

public partial class App : System.Windows.Application
{
    public static IServiceProvider ServiceProvider { get; private set; } = null!;

    public static bool IsReadOnlyMode =>
        ServiceProvider.GetRequiredService<IReadOnlyModeService>().IsReadOnlyMode;
    public static string ReadOnlyModeReason =>
        ServiceProvider.GetRequiredService<IReadOnlyModeService>().Reason;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        AppDomain.CurrentDomain.UnhandledException += (s, args) =>
        {
            var ex = args.ExceptionObject as Exception ?? new InvalidOperationException("Excepción no identificada.");
            System.Windows.MessageBox.Show(
                $"Fallo crítico en el arranque del sistema:\n\nExcepción: {ex.Message}",
                "Error de Inicialización",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Log.Fatal(ex, "Fallo catastrófico no controlado en OnStartup.");

            var handler = ServiceProvider?.GetService<IExceptionDegradationHandler>();
            handler?.HandleCriticalFailureAsync(ex, "Unhandled exception during startup").GetAwaiter().GetResult();
        };

        try
        {
            ConfigureServices();

            Task.Run(async () =>
            {
                await InitializeComplianceAndLicenseAsync();
                await InitializeDatabaseAsync();
                await InitializeSystemClockMonitorAsync();
            }).GetAwaiter().GetResult();

            Dispatcher.Invoke(() =>
            {
                ShowSplashScreen();
            });
        }
        catch (Exception ex)
        {
            var handler = ServiceProvider?.GetService<IExceptionDegradationHandler>();
            handler?.HandleCriticalFailureAsync(ex, "Startup configuration failure").GetAwaiter().GetResult();

            System.Windows.MessageBox.Show(
                $"Error inmediato durante la inyección de dependencias o configuración del Host:\n\n{ex.Message}",
                "Fallo Crítico de Dependencias",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Log.Fatal(ex, "Error fatal en el bloque de configuración de servicios e infraestructura.");
        }
    }

    private void ConfigureServices()
    {
        var services = new ServiceCollection();

        var logPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SoftwareOS", "logs", "app.log");
        Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(logPath, rollingInterval: RollingInterval.Day)
            .WriteTo.Debug()
            .CreateLogger();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var tempServices = new ServiceCollection();
        tempServices.AddLogging(builder => builder.AddSerilog());
        tempServices.AddSingleton<OS.Infrastructure.Security.ISecureCredentialService, OS.Infrastructure.Security.SecureCredentialService>();

        var tempServiceProvider = tempServices.BuildServiceProvider();
        var credentialService = tempServiceProvider.GetRequiredService<OS.Infrastructure.Security.ISecureCredentialService>();
        credentialService.InitializeDefaultCredentials(configuration);

        var secureConfiguration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddEnvironmentVariables()
            .AddSecureCredentialConfiguration(credentialService)
            .Build();

        services.AddSingleton<IConfiguration>(secureConfiguration);
        services.AddSingleton<OS.Infrastructure.Security.ISecureCredentialService>(credentialService);
        services.AddLogging(builder => builder.AddSerilog());

        services.AddInfrastructureServices(secureConfiguration);

        // === NUEVO: Servicios de Licenciamiento con Firma Digital RSA-4096 ===
        services.AddSingleton(Log.Logger); // Inyectar ILogger
        services.AddSingleton<OS.Infrastructure.Security.LicenseSecurityProvider>();
        services.AddSingleton<OS.Infrastructure.Security.LicenseEnforcementEngine>();
        services.AddSingleton<OS.Infrastructure.Security.LicenseStateEncryption>();
        services.AddSingleton<OS.Infrastructure.Security.FeatureGuard>();
        services.AddTransient<OS.Infrastructure.Security.LicenseBootstrapper>();
        services.AddSingleton<OS.Infrastructure.Security.LicenseDataIntegrityGuard>();

        // Register DeploymentMode infrastructure
        services.AddSingleton<IDeploymentModeService, DeploymentModeService>();
        services.AddSingleton<IComplianceManager, ComplianceManager>();
        services.AddSingleton<DemoDataSeeder>();

        // Mapeos y validadores
        var mapperConfiguration = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>(), NullLoggerFactory.Instance);
        services.AddSingleton<IMapper>(mapperConfiguration.CreateMapper());
        services.AddSingleton<IValidator<CreateUserDto>, CreateUserValidator>();
        services.AddSingleton<IValidator<UpdateUserDto>, UpdateUserValidator>();
        services.AddSingleton<IValidator<CreatePatientDto>, CreatePatientValidator>();
        services.AddSingleton<IValidator<UpdatePatientDto>, UpdatePatientValidator>();
        services.AddSingleton<IValidator<CreateProductDto>, CreateProductValidator>();
        services.AddSingleton<IValidator<UpdateProductDto>, UpdateProductValidator>();

        // Servicios de aplicación
        services.AddTransient<IUserService, UserService>();
        services.AddTransient<IPatientService, PatientService>();
        services.AddTransient<IProductService, ProductService>();
        services.AddTransient<IAuthService, AuthService>();
        services.AddTransient<IPrivacyRightsService, PrivacyRightsService>();
        services.AddTransient<IAuthorizedPersonnelService, AuthorizedPersonnelService>();
        services.AddSingleton<IDeviceLifecycleService, DeviceLifecycleService>();
        services.AddTransient<IDataImportService, DataImportService>();
        services.AddTransient<IClinicalEncounterService, ClinicalEncounterService>();
        services.AddTransient<ISurgicalSchedulingService, SurgicalSchedulingService>();
        services.AddTransient<IPatientChartService, PatientChartService>();
        services.AddTransient<ILabOrderService, LabOrderService>();
        services.AddTransient<IImagingOrderService, ImagingOrderService>();
        services.AddTransient<IAppointmentService, AppointmentService>();
        services.AddTransient<INavigationService, NavigationService>();
        services.AddSingleton<IInactivityTimerService, InactivityTimerService>();
        services.AddSingleton<IPrivacyShieldService, PrivacyShieldService>();
        services.AddScoped<OS.Core.Application.Interfaces.IEquipmentAuthorizationService, OS.Infrastructure.Services.EquipmentAuthorizationService>();
        services.AddScoped<OS.Core.Application.Interfaces.ISecondaryNodeAuthenticationService, OS.Infrastructure.Services.SecondaryNodeAuthenticationService>();

        // ViewModels
        services.AddTransient<MainViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<PatientsViewModel>();
        services.AddTransient<ProductsViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<RoleBasedUIViewModel>();
        services.AddTransient<LastBackupWidgetViewModel>();
        services.AddTransient<AuditTimelineViewModel>();
        services.AddTransient<SpecialtyManagementViewModel>();
        services.AddSingleton<PrivacyShieldViewModel>();
        services.AddSingleton<INotificationService, NotificationService>();
        services.AddSingleton<IFormValidationService, FormValidationService>();
        services.AddSingleton<IDataTableService, DataTableService>();
        services.AddSingleton<ILoadingService, LoadingService>();
        services.AddTransient<IRbacNavigationMiddleware, RbacNavigationMiddleware>();
        services.AddSingleton<IRoleBasedUIFilterService, RoleBasedUIFilterService>();
        services.AddSingleton<IGlobalExceptionHandler, GlobalExceptionHandler>();
        services.AddSingleton<ILocalizationService, LocalizationService>();
        services.AddTransient<SplashWindow>();
        services.AddSingleton<ILocaleService, LocaleService>();

        ServiceProvider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        // Subscribe to global input events for privacy shield activity detection
        var privacyShield = ServiceProvider.GetRequiredService<OS.Presentation.Services.IPrivacyShieldService>();
        System.Windows.Input.InputManager.Current.PreProcessInput += (sender, e) =>
        {
            // Any input (mouse, keyboard, stylus) resets shield activity
            privacyShield.ResetActivity();
        };
    }

    private async Task InitializeComplianceAndLicenseAsync()
    {
        var complianceManager = ServiceProvider.GetRequiredService<IComplianceManager>();

#if LANG_ES
        complianceManager.InitializeForRegion(OS.Domain.Enums.ComplianceRegion.MexicoLfpdppp, OS.Domain.Enums.Language.Spanish);
#else
        complianceManager.InitializeForRegion(OS.Domain.Enums.ComplianceRegion.UsaHipaa, OS.Domain.Enums.Language.English);
#endif

        // === CANONICAL: DEVELOPER mode skips all license validations ===
        var deploymentModeService = ServiceProvider.GetRequiredService<IDeploymentModeService>();
        if (deploymentModeService.CurrentLicenseMode == LicenseMode.Developer)
        {
            Log.Information("DEVELOPER mode detected - skipping license validation");
            return;
        }

        // === NUEVO: Bootstrap de Licencia con Firma Digital RSA-4096 ===
        try
        {
            var bootstrapper = ServiceProvider.GetRequiredService<OS.Infrastructure.Security.LicenseBootstrapper>();
            var bootstrapResult = await bootstrapper.InitializeLicenseAsync();

            if (!bootstrapResult.Success)
            {
                if (bootstrapResult.IsLockdownRequired)
                {
                    Log.Fatal("Validación de licencia fallida. Sistema entrará en LOCKDOWN. Razón: {Reason}",
                        bootstrapResult.Message);
                    throw new System.Security.SecurityException(bootstrapResult.Message);
                }
                else
                {
                    Log.Warning("Advertencia de licencia: {Message}", bootstrapResult.Message);
                }
            }
            else
            {
                Log.Information("Licencia validada exitosamente: {Message}", bootstrapResult.Message);

                if (bootstrapResult.RequiresGraceMessage)
                {
                    Log.Warning("Sistema en período de gracia. Vencimiento próximo.");
                }
            }

            var featureStatus = bootstrapper.GetFeatureStatus();
            Log.Information("Estado de características - DeploymentMode: {Mode}, NetworkService: {Network}, Días hasta expiry: {Days}",
                featureStatus.DeploymentMode, featureStatus.NetworkServiceEnabled, featureStatus.DaysUntilExpiry);

            if (!string.IsNullOrWhiteSpace(bootstrapResult.State?.DeploymentMode))
            {
                var licenseDeploymentModeService = ServiceProvider.GetRequiredService<IDeploymentModeService>();
                licenseDeploymentModeService.SetLicenseMode(bootstrapResult.State.DeploymentMode);
                Log.Information("Deployment mode overridden by license metadata: {LicenseMode} -> {ResolvedMode}",
                    bootstrapResult.State.DeploymentMode,
                    licenseDeploymentModeService.CurrentMode);
            }
        }
        catch (System.Security.SecurityException ex)
        {
            Log.Fatal(ex, "Error de seguridad en validación de licencia");
            throw;
        }

        // Deployment mode determines if license validation is required
        if (!deploymentModeService.Capabilities.RequiresLicense)
        {
            var auditService = ServiceProvider.GetRequiredService<AppAuditService>();
            await auditService.LogInfoAsync("DEPLOYMENT_MODE", "MODE_STARTED", $"Deployment mode initialized: {deploymentModeService.CurrentMode} - license validation bypassed");
            return;
        }

        // FASE 0 — Validación local; NIP se solicita en UI (Splash) si es obligatorio
        var licenseService = ServiceProvider.GetRequiredService<ILicenseService>();
        await licenseService.ValidateCurrentMachineAsync().ConfigureAwait(false);
        await licenseService.CheckAndActivatePendingLicenseAsync(string.Empty).ConfigureAwait(false);
        ServiceProvider.GetRequiredService<IReadOnlyModeService>().Refresh();
    }

    private async Task InitializeDatabaseAsync()
    {
        try
        {
            await ServiceProvider.InitializeDatabaseAsync().ConfigureAwait(false);

            // Seed demo data if write operations are not allowed (Demo mode)
            var deploymentModeService = ServiceProvider.GetRequiredService<IDeploymentModeService>();
            if (!deploymentModeService.Capabilities.AllowsWriteOperations)
            {
                var demoDataSeeder = ServiceProvider.GetRequiredService<DemoDataSeeder>();
                await demoDataSeeder.SeedIfEmptyAsync().ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            var handler = ServiceProvider.GetService<IExceptionDegradationHandler>();
            if (handler != null)
            {
                await handler.HandleCriticalFailureAsync(ex, "Database initialization").ConfigureAwait(false);
            }

#if DEMO_VERSION
            await Task.CompletedTask;
#else
            // Degrade to read-only without terminating the process.
#endif
        }
    }

    private async Task InitializeSystemClockMonitorAsync()
    {
        try
        {
            // Get the SystemClockMonitor singleton
            var monitor = ServiceProvider.GetRequiredService<OS.Core.Application.Interfaces.ISystemClockMonitor>();

            // Subscribe to lifecycle events
            monitor.ExpiryStateChanged += (s, e) =>
            {
                Log.Warning("License expiry state changed: {PreviousState} → {CurrentState}. Details: {Details}",
                    e.PreviousState, e.CurrentState, e.Details);

                // Notify user if entering grace period
                if (e.CurrentState == OS.Domain.Enums.LicenseExpiryState.InGrace)
                {
                    var notificationService = ServiceProvider.GetService<INotificationService>();
                    if (notificationService != null)
                    {
                        notificationService.ShowBanner(
                            NotificationType.Warning,
                            $"⚠ Licencia en período de gracia. {e.Details}", isDismissible: false);
                    }
                }

                // Mark as expired if grace period exceeded
                if (e.CurrentState == OS.Domain.Enums.LicenseExpiryState.Expired)
                {
                    Log.Fatal("System entering lockdown due to license expiration");
                    // The system will be locked down by the monitor; UI will respond in next poll cycle
                }
            };

            monitor.ClockTamperingDetected += (s, e) =>
            {
                Log.Fatal(
                    "🚨 SECURITY INCIDENT: Clock tampering detected! Expected minimum: {Expected}, Actual: {Actual}, Discrepancy: {Discrepancy}",
                    e.ExpectedMinimumTime, e.ActualTime, e.Discrepancy);

                var handler = ServiceProvider.GetService<IExceptionDegradationHandler>();
                handler?.HandleCriticalFailureAsync(
                    new System.Security.SecurityException("Clock tampering detected - system locked"),
                    "Clock tampering security incident").GetAwaiter().GetResult();
            };

            monitor.LockdownInitiated += (s, e) =>
            {
                Log.Error("System lockdown initiated: {Reason}", e.Reason);
                // Lock the system in read-only mode; UI will display blocked state
                var notificationService = ServiceProvider.GetService<INotificationService>();
                if (notificationService != null)
                {
                    notificationService.ShowBanner(
                        NotificationType.Error,
                        "❌ Licencia expirada. Sistema bloqueado. Contacte con administración.", isDismissible: false);
                }
            };

            // Initialize the monitor (starts background monitoring)
            await monitor.InitializeAsync().ConfigureAwait(false);

            Log.Information("SystemClockMonitor initialized successfully. Lifecycle monitoring active.");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error initializing SystemClockMonitor");
            throw;
        }
    }


    private void ShowSplashScreen()
    {
        // SplashWindow depende de servicios Scoped (ISecondaryNodeAuthenticationService →
        // IEquipmentAuthorizationService). Con ValidateScopes=true no pueden resolverse desde
        // el Root Provider, por lo que se crea un scope dedicado cuya vida se ata a la ventana.
        var scope = ServiceProvider.CreateScope();
        var splash = scope.ServiceProvider.GetRequiredService<SplashWindow>();
        splash.Closed += (_, _) => scope.Dispose();
        splash.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
