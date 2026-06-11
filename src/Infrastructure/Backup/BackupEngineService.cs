using Microsoft.Extensions.Configuration;
using OS.Application.Interfaces;

namespace OS.Infrastructure.Backup;

public interface IBackupEngineService
{
    Task StartAsync(CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
    Task<BackupResult> ExecuteBackupNowAsync();
}

public sealed class BackupEngineService : IBackupEngineService
{
    private readonly IBackupService _backupService;
    private readonly IScheduledBackupService _scheduledBackupService;
    private readonly IAuditService _auditService;
    private readonly IConfiguration _configuration;
    private readonly bool _autoBackupEnabled;
    private readonly BackupStorageLocation _location;
    private readonly string _backupDirectory;
    private readonly TimeSpan _scheduledTime;
    private readonly int _retentionDays;
    private bool _started;

    public BackupEngineService(
        IBackupService backupService,
        IScheduledBackupService scheduledBackupService,
        IAuditService auditService,
        IConfiguration configuration)
    {
        _backupService = backupService ?? throw new ArgumentNullException(nameof(backupService));
        _scheduledBackupService = scheduledBackupService ?? throw new ArgumentNullException(nameof(scheduledBackupService));
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));

        _autoBackupEnabled = _configuration.GetValue("Backup:EnableAutomaticBackups", true);
        _backupDirectory = GetBackupDirectory();
        _scheduledTime = GetScheduledTime();
        _location = ParseBackupLocation(_configuration["Backup:BackupLocation"] ?? string.Empty);
        _retentionDays = _configuration.GetValue("Backup:RetentionDays", 30);
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (!_autoBackupEnabled)
        {
            await _auditService.LogInfoAsync(
                "BACKUP",
                "BACKUP_ENGINE_DISABLED",
                "El motor de backup automático está deshabilitado por configuración.",
                null).ConfigureAwait(false);
            return;
        }

        Directory.CreateDirectory(_backupDirectory);
        await CleanupOldBackupsOnStartupAsync().ConfigureAwait(false);

        _scheduledBackupService.Start(_scheduledTime, _location, _backupDirectory);
        _started = true;

        await _auditService.LogInfoAsync(
            "BACKUP",
            "BACKUP_ENGINE_STARTED",
            $"Motor de backup automático iniciado. Próximo backup programado para las {_scheduledTime:hh\\:mm} en {_backupDirectory}.",
            null).ConfigureAwait(false);
    }

    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (!_started)
            return Task.CompletedTask;

        _scheduledBackupService.Stop();
        _started = false;

        return _auditService.LogInfoAsync(
            "BACKUP",
            "BACKUP_ENGINE_STOPPED",
            "El motor de backup automático ha sido detenido.",
            null);
    }

    public Task<BackupResult> ExecuteBackupNowAsync()
    {
        if (!_started)
        {
            Directory.CreateDirectory(_backupDirectory);
        }

        return _scheduledBackupService.ExecuteBackupNowAsync();
    }

    private string GetBackupDirectory()
    {
        var backupDirectory = _configuration["Backup:BackupDirectory"];
        if (string.IsNullOrWhiteSpace(backupDirectory))
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SoftwareOS", "ClinicOS", "Backups");
        }

        return Path.GetFullPath(backupDirectory);
    }

    private TimeSpan GetScheduledTime()
    {
        if (TimeSpan.TryParse(_configuration["Backup:ScheduledTime"], out var scheduledTime) && scheduledTime >= TimeSpan.Zero && scheduledTime < TimeSpan.FromDays(1))
            return scheduledTime;

        var intervalHours = _configuration.GetValue("Backup:BackupIntervalHours", 24);
        if (intervalHours > 0 && intervalHours < 24)
        {
            return DateTime.Now.AddHours(intervalHours).TimeOfDay;
        }

        return TimeSpan.FromHours(2);
    }

    private static BackupStorageLocation ParseBackupLocation(string value)
    {
        return Enum.TryParse<BackupStorageLocation>(value, ignoreCase: true, out var location)
            ? location
            : BackupStorageLocation.LocalDisk;
    }

    private async Task CleanupOldBackupsOnStartupAsync()
    {
        if (_retentionDays <= 0)
            return;

        try
        {
            var deleted = await _backupService.CleanupOldBackupsAsync(_backupDirectory, _retentionDays).ConfigureAwait(false);
            if (deleted > 0)
            {
                await _auditService.LogInfoAsync(
                    "BACKUP",
                    "BACKUP_RETENTION_STARTUP_CLEANUP",
                    $"Se eliminaron {deleted} backups antiguos al iniciar el motor. Política: {_retentionDays} días.",
                    null).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            await _auditService.LogWarningAsync(
                "BACKUP",
                "BACKUP_RETENTION_CLEANUP_FAILED",
                $"No se pudo ejecutar la limpieza de backups antiguos: {ex.Message}",
                null).ConfigureAwait(false);
        }
    }
}
