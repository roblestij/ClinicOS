using ClinicOS.Resilience;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OS.Infrastructure.Data.Configuration;
using OS.Infrastructure.Configuration;
using OS.Application.Interfaces;
using OS.Application.Services;
using OS.Core.Application.Interfaces;
using OS.Domain.Interoperability;
using OS.Domain.Interfaces;
using OS.Infrastructure.Data;
using OS.Infrastructure.Health;
using OS.Infrastructure.Security;
using OS.Infrastructure.Reporting;
using OS.Infrastructure.Printing;
using OS.Infrastructure.Logging;
using OS.Infrastructure.Caching;
using OS.Infrastructure.Background;
using OS.Infrastructure.Backup;
using OS.Infrastructure.Services;
using OS.Infrastructure.Services.Media;
using OS.Infrastructure.Interoperability;
using OS.Infrastructure.Services.Migration;
using OS.Infrastructure.Terminology;
using OS.Infrastructure.Compliance;
using ApplicationAuditService = OS.Application.Interfaces.IAuditService;
using ApplicationUnitOfWork = OS.Application.Interfaces.IUnitOfWork;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Serilog;

namespace OS.Infrastructure;

/// <summary>
/// Extensiones para registrar los servicios de Infrastructure en el contenedor de inyección de dependencias.
/// Persistencia exclusiva: PostgreSQL portable (clinicos_db, licenses_db, audit_db).
/// </summary>
public static class InfrastructureServiceExtensions
{
    /// <summary>
    /// Registra infraestructura offline-first: PostgreSQL embebido, seguridad, repositorios y auditoría.
    /// </summary>
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.TryAddSingleton<IHardwareIdentifier, HardwareIdentifier>();
        services.TryAddSingleton<IEncryptionService>(provider =>
        {
            var hardwareId = provider.GetRequiredService<IHardwareIdentifier>()
                .GetHardwareIdAsync()
                .GetAwaiter()
                .GetResult();
            return new EncryptionService(new OS.Infrastructure.Security.HardwareId(hardwareId.CpuId, hardwareId.MotherboardId));
        });
        // FASE 0 — Interceptor antes de DbContext (enforcement centralizado de escritura)
        services.AddScoped<LicenseValidationInterceptor>();

        services.AddMultiDbContexts(configuration);

        services.AddScoped<ClinicDbContext>();
        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ClinicDbContext>());

        services.AddScoped<ApplicationUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(OS.Application.Interfaces.IRepository<>), typeof(Repository<>));
        services.AddScoped<ApplicationAuditService, AuditService>();
        services.AddSingleton<LicenseService>();
        services.AddSingleton<ILicenseService>(provider => provider.GetRequiredService<LicenseService>());
        services.AddSingleton<RuntimeAccessPolicyFallback>(provider => new RuntimeAccessPolicyFallback(provider.GetRequiredService<LicenseService>()));
        services.AddSingleton<IRuntimeAccessPolicy>(provider => provider.GetRequiredService<RuntimeAccessPolicyFallback>());
        services.AddSingleton<IExceptionDegradationHandler, ExceptionDegradationHandler>();
        services.AddSingleton<IReadOnlyModeService, ReadOnlyModeService>();

        // FASE 2 — Lifecycle Monitoring & Anti-Tampering
        var licenseDir = Environment.GetEnvironmentVariable("CLINICOS_LICENSE_DIR");
        if (string.IsNullOrWhiteSpace(licenseDir))
        {
            licenseDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "SoftwareOS",
                "ClinicOS",
                "Licensing");
        }
        services.AddSingleton<ITimeTamperingDetectionService>(provider =>
            new TimeTamperingDetectionService(licenseDir));
        services.AddSingleton<ISystemClockMonitor, SystemClockMonitor>();

        var baseDatabaseDir = Path.Combine(AppContext.BaseDirectory, "Database");
        var targetBinDir = Path.Combine(baseDatabaseDir, "bin");
        var targetDataDir = Path.Combine(targetBinDir, "pgsql", "data");
        var certDir = Environment.GetEnvironmentVariable("CLINICOS_POSTGRES_TLS_DIR");
        if (string.IsNullOrWhiteSpace(certDir))
            certDir = ClinicOsCertificatePaths.GetPostgresTlsDirectory();

        services.AddSingleton(_ =>
            new PostgresProcessManager(targetBinDir, targetDataDir, certDir));
        services.AddSingleton<PostgresStartupHealthCheck>();
        services.AddSingleton<IIntegrityCheckService, IntegrityCheckService>();
        services.AddSingleton<IIdentityEngine, Security.IdentityEngine>();
        services.AddScoped<IDataProjectionService, DataProjectionService>();
        services.AddSingleton<IClinicalEventBus, ClinicalEventBus>();
        services.AddSingleton<IMediaProcessingPipeline, MediaProcessingPipeline>();

        services.AddSingleton<IPasswordHashingService, PasswordHashingService>();
        services.AddSingleton<ITlsCertificateValidator, TlsCertificateValidator>();
        services.AddSingleton<IDataDirectoryProtectionService, DataDirectoryProtectionService>();
        services.AddSingleton<ISecureCredentialService, SecureCredentialService>();
        services.AddScoped<IPasswordHistoryService, PasswordHistoryService>();
        services.AddScoped<ILoginAttemptTracker, LoginAttemptTracker>();
        services.AddScoped<IAnonymizationService, AnonymizationService>();

        services.AddMemoryCache();
        services.AddScoped<IRbacPolicyService, RbacPolicyService>();
        services.AddScoped<ISessionManagementService, SessionManagementService>();

        services.AddScoped<IAuditIntegrityValidator, AuditIntegrityValidator>();
        services.AddScoped<IAuditHashWriter, AuditHashWriter>();
        services.AddSingleton<IAuditIntegrityMonitor, AuditIntegrityMonitor>();
        services.AddScoped<IAuditWitnessService, AuditWitnessService>();
        services.AddScoped<IAuditReportExporter, AuditReportExporter>();

        // services.AddTransient<IPasswordRecoveryService, PasswordRecoveryService>();
        services.AddTransient<ILicenseApprovalService, LicenseApprovalService>();
        services.AddTransient<ILicenseReceptionService, LicenseReceptionService>();
        // services.AddSingleton<ILicenseLimitAlertService, LicenseLimitAlertService>();
        services.AddTransient<IPrintAuditService, PrintAuditService>();
        services.AddTransient<IBinaryExtractionService, BinaryExtractionService>();
        services.AddTransient<OS.Infrastructure.Backup.IBackupService, ClinicOS.Resilience.BackupService>();
        services.AddSingleton<IBackupReminderService, BackupReminderService>();
        services.AddSingleton<IScheduledBackupService, ScheduledBackupService>();
        services.AddSingleton<IBackupEngineService, BackupEngineService>();
        services.AddSingleton<IHealthMonitorService, HealthMonitorService>();
        services.AddTransient<IEncryptedConfigurationService, EncryptedConfigurationService>();
        services.AddSingleton<IStructuredLoggingService, StructuredLoggingService>();
        services.AddSingleton<CentralizedConfigurationService>();
        services.AddSingleton<StandaloneCentralizedConfigurationService>();
        services.AddSingleton<ICentralizedConfigurationService>(provider =>
        {
            var deploymentMode = provider.GetService<IDeploymentModeService>();
            return deploymentMode?.IsStandalone == true
                ? (ICentralizedConfigurationService)provider.GetRequiredService<StandaloneCentralizedConfigurationService>()
                : provider.GetRequiredService<CentralizedConfigurationService>();
        });
        services.AddSingleton<IHealthCheckService, HealthCheckService>();
        services.AddSingleton<IDistributedCacheService, DistributedCacheService>();
        services.AddScoped<ILicenseValidationService, LicenseValidationService>();
        services.AddSingleton<IBackgroundJobService, BackgroundJobService>();
        services.AddScoped<LicenseAttackProtectionService>();

        services.AddScoped<IModuleManagementService, Services.ModuleManagementService>();
        services.AddScoped<IUserRegistrationService, Services.UserRegistrationService>();
        services.AddScoped<IImmutableAuditService, Services.ImmutableAuditService>();
        services.AddScoped<IOrderAlertService, Services.OrderAlertService>();
        services.AddScoped<ISpecialtyService, SpecialtyService>();
        services.AddScoped<IClinicalEncounterService, ClinicalEncounterService>();
        services.AddScoped<IClinicalAlertService, ClinicalDecisionSupportService>();
        services.AddScoped<IClinicalRuleService, ClinicalDecisionSupportService>();
        services.AddScoped<IPreventiveFollowUpService, ClinicalDecisionSupportService>();
        services.AddScoped<IClinicalDashboardService, ClinicalDecisionSupportService>();
        services.AddScoped<IClinicalRiskEngine, ClinicalRiskEngine>();
        services.AddScoped<InteroperabilityGateway>();
        services.AddScoped<StandaloneInteroperabilityGateway>();
        services.AddScoped<IInteroperabilityGateway>(provider =>
        {
            var deploymentMode = provider.GetService<IDeploymentModeService>();
            return deploymentMode?.IsStandalone == true
                ? (IInteroperabilityGateway)provider.GetRequiredService<StandaloneInteroperabilityGateway>()
                : provider.GetRequiredService<InteroperabilityGateway>();
        });
        services.AddScoped<IInteroperabilityAdminService, InteroperabilityAdminService>();
        services.AddScoped<ITerminologyRepository, TerminologyRepository>();
        services.AddScoped<ILabOrderService, LabOrderService>();
        services.AddScoped<IImagingOrderService, ImagingOrderService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IPatientTimelineService, PatientTimelineService>();
        services.AddScoped<IPatientChartService, PatientChartService>();
        services.AddScoped<IEditionAccessService, EditionAccessService>();
        services.AddSingleton<INavigationEditionGate, NavigationEditionGate>();
        services.AddScoped<IComplianceEvidenceService, ComplianceEvidenceService>();
        services.AddSingleton<IMigrationProfileCatalog, Services.Migration.MigrationProfileCatalog>();
        services.AddScoped<IMigrationTraceabilityService, MigrationTraceabilityService>();
        services.AddScoped<IDataImportService, DataImportService>();
        services.AddScoped<IHistoricalRetentionService, HistoricalRetentionService>();
        services.AddScoped<ILicenseHardwareGuardService, LicenseHardwareGuardService>();
        services.AddScoped<InstallationValidatorService>();

        services.AddScoped<IWarehouseService, WarehouseService>();
        services.AddScoped<IPharmacyService, PharmacyService>();
        services.AddScoped<IProductService, Application.Services.ProductService>();
        services.AddScoped<IFinancialService, FinancialService>();
        services.AddScoped<IPatientEngagementService, PatientEngagementService>();
        services.AddScoped<IOrganizationSettingsService, OrganizationSettingsService>();
        services.AddScoped<IRecoveryValidationService, RecoveryValidationService>();
        services.AddScoped<ISurgicalSchedulingService, SurgicalSchedulingService>();
        services.AddScoped<ISpecialtyMarketplaceService, SpecialtyMarketplaceService>();
        services.AddScoped<IOutcomeTrackingService, OutcomeTrackingService>();
        services.AddScoped<IExecutiveDashboardService, ExecutiveDashboardService>();
        services.AddScoped<ClinicalTraceabilityService>();

        // FASE 3 — Equipment Authorization & Admin Delegation
        services.AddScoped<IComplianceChecker, ComplianceChecker>();
        services.AddScoped<IEquipmentAuthorizationService, EquipmentAuthorizationService>();
        services.AddScoped<IAdminModuleGuard, AdminModuleGuard>();
        services.AddScoped<ISecondaryNodeAuthenticationService, SecondaryNodeAuthenticationService>();

        return services;
    }

    public static async Task InitializeDatabaseAsync(this IServiceProvider services)
    {
        Log.Information("=== Database Initialization - BEGIN ===");
        Log.Information("AppContext.BaseDirectory: {BaseDirectory}", AppContext.BaseDirectory);

        try
        {
            var dataProtectionService = services.GetService<IDataDirectoryProtectionService>();
            if (dataProtectionService is not null)
            {
                var targetRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SoftwareOS", "ClinicOS");
                var targetDataDir = Path.Combine(targetRoot, "pg_data");
                Log.Information("Initializing protected data directory: {DataDir}", targetDataDir);
                await dataProtectionService.InitializeProtectedDataDirectoryAsync(targetDataDir).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo inicializar la protección del directorio local de PostgreSQL.");
        }

        try
        {
            var integrityCheck = services.GetService<IIntegrityCheckService>();
            if (integrityCheck is not null)
            {
                Log.Information("Executing PostgreSQL integrity validation before startup...");
                await integrityCheck.VerifyAndRestoreAsync().ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "La verificación de integridad no pudo completarse; se continuará con el inicio en modo degradado si es necesario.");
        }

        try
        {
            var deploymentModeService = services.GetService<IDeploymentModeService>();
            if (deploymentModeService?.IsLan == true)
            {
                Log.Information("Network/LAN deployment detected; skipping embedded PostgreSQL startup.");
            }
            else
            {
                var pgManager = services.GetService<PostgresProcessManager>();
                if (pgManager is not null)
                {
                    Log.Information("Starting PostgreSQL process manager...");
                    await pgManager.StartAsync().ConfigureAwait(false);
                    Log.Information("PostgreSQL process manager started successfully");
                }
                else
                {
                    Log.Warning("PostgresProcessManager not found in service provider");
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "PostgreSQL portable no inició durante la inicialización de base de datos.");
            throw;
        }

        Log.Information("Starting database migrations...");
        await MultiDbContextConfiguration.MigrateAllDatabasesAsync(services);

        try
        {
            var healthMonitor = services.GetService<IHealthMonitorService>();
            if (healthMonitor is not null)
            {
                Log.Information("Starting internal health monitor...");
                await healthMonitor.StartAsync().ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo iniciar el monitoreo de salud interno.");
        }

        try
        {
            var backupEngine = services.GetService<IBackupEngineService>();
            if (backupEngine is not null)
            {
                Log.Information("Starting automatic backup engine...");
                await backupEngine.StartAsync().ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "No se pudo iniciar el motor de backup automático.");
        }

        Log.Information("=== Database Initialization - COMPLETE ===");
    }

    /// <summary>
    /// Semilla demo tras licencia válida (invocar desde Presentation en builds Demo).
    /// </summary>
    public static Task SeedDemoDataAsync(this IServiceProvider services) =>
        DemoDataSeederMultiDb.SeedAsync(services);

    private sealed class StandaloneInteroperabilityGateway : IInteroperabilityGateway
    {
        public Task<InteropMessageEnvelope> SendHl7V2Async(string messageType, string payload, Guid? patientId = null, CancellationToken cancellationToken = default) =>
            Task.FromException<InteropMessageEnvelope>(new NotSupportedException("Interoperability is disabled in Standalone deployment mode."));

        public Task<InteropMessageEnvelope> ExportFhirR4Async(string resourceType, string jsonPayload, Guid? patientId = null, CancellationToken cancellationToken = default) =>
            Task.FromException<InteropMessageEnvelope>(new NotSupportedException("Interoperability is disabled in Standalone deployment mode."));

        public Task<InteropMessageEnvelope> ImportFhirR4Async(string jsonPayload, CancellationToken cancellationToken = default) =>
            Task.FromException<InteropMessageEnvelope>(new NotSupportedException("Interoperability is disabled in Standalone deployment mode."));

        public Task<DicomStudyReference> RegisterDicomStudyAsync(DicomStudyReference reference, CancellationToken cancellationToken = default) =>
            Task.FromException<DicomStudyReference>(new NotSupportedException("Interoperability is disabled in Standalone deployment mode."));

        public Task<string> InvokeRestEndpointAsync(string endpoint, string method, string? body = null, CancellationToken cancellationToken = default) =>
            Task.FromException<string>(new NotSupportedException("Interoperability is disabled in Standalone deployment mode."));

        public Task<IReadOnlyList<InteropMessageEnvelope>> GetPendingMessagesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult((IReadOnlyList<InteropMessageEnvelope>)Array.Empty<InteropMessageEnvelope>());

        public Task<IReadOnlyList<InteropMessageEnvelope>> GetRecentEnvelopesAsync(int limit = 100, CancellationToken cancellationToken = default) =>
            Task.FromResult((IReadOnlyList<InteropMessageEnvelope>)Array.Empty<InteropMessageEnvelope>());
    }

    private sealed class StandaloneCentralizedConfigurationService : ICentralizedConfigurationService
    {
        public Task<ApplicationConfiguration> LoadConfigurationAsync(string configPath) =>
            Task.FromException<ApplicationConfiguration>(new NotSupportedException("Centralized configuration is not available in Standalone deployment mode."));

        public Task SaveConfigurationAsync(string configPath, ApplicationConfiguration configuration) =>
            Task.FromException(new NotSupportedException("Centralized configuration is not available in Standalone deployment mode."));

        public ConfigurationValidationResult ValidateConfiguration(ApplicationConfiguration configuration) =>
            new ConfigurationValidationResult
            {
                IsValid = false,
                Errors = { "Centralized configuration is not available in Standalone deployment mode." }
            };

        public ApplicationConfiguration GetCurrentConfiguration() =>
            throw new NotSupportedException("Centralized configuration is not available in Standalone deployment mode.");

        public void SetCurrentConfiguration(ApplicationConfiguration configuration) =>
            throw new NotSupportedException("Centralized configuration is not available in Standalone deployment mode.");
    }
}
