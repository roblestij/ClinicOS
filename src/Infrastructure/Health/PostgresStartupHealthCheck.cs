using System;
using System.Diagnostics;
using OS.Infrastructure.Data;
using Serilog;

namespace OS.Infrastructure.Health;

public sealed class PostgresStartupHealthCheck
{
    private const int StartupTimeoutSeconds = 20;
    private readonly PostgresProcessManager _processManager;

    public PostgresStartupHealthCheck(PostgresProcessManager processManager)
    {
        _processManager = processManager ?? throw new ArgumentNullException(nameof(processManager));
    }

    public async Task<PostgresStartupHealthCheckResult> CheckAsync(CancellationToken cancellationToken = default)
    {
        Log.Information("=== PostgreSQL Startup Health Check - BEGIN ===");
        var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
        var runtimeBinDirectory = Path.Combine(baseDirectory, "Database", "bin");
        var runtimePostgresPath = Path.Combine(runtimeBinDirectory, "postgres.exe");
        var runtimePgIsReadyPath = Path.Combine(runtimeBinDirectory, "pg_isready.exe");

        Log.Information("BaseDirectory: {BaseDirectory}", baseDirectory);
        Log.Information("RuntimeBinDirectory: {RuntimeBinDirectory}", runtimeBinDirectory);
        Log.Information("RuntimePostgresPath: {RuntimePostgresPath}", runtimePostgresPath);
        Log.Information("RuntimePgIsReadyPath: {RuntimePgIsReadyPath}", runtimePgIsReadyPath);
        Log.Information("Bin directory exists: {BinExists}", Directory.Exists(runtimeBinDirectory));
        Log.Information("postgres.exe exists: {PostgresExists}", File.Exists(runtimePostgresPath));
        Log.Information("pg_isready.exe exists: {PgIsReadyExists}", File.Exists(runtimePgIsReadyPath));

        if (!File.Exists(runtimePostgresPath))
        {
            Log.Error("postgres.exe NOT FOUND at {Path}", runtimePostgresPath);
            return PostgresStartupHealthCheckResult.Fail(
                $"No se encontró postgres.exe en la carpeta de salida. Expected: {runtimePostgresPath}",
                runtimePostgresPath);
        }

        if (!File.Exists(runtimePgIsReadyPath))
        {
            Log.Error("pg_isready.exe NOT FOUND at {Path}", runtimePgIsReadyPath);
            return PostgresStartupHealthCheckResult.Fail(
                $"No se encontró pg_isready.exe en la carpeta de salida. Expected: {runtimePgIsReadyPath}",
                runtimePostgresPath);
        }

        try
        {
            Log.Information("Starting PostgreSQL process manager...");
            await _processManager.StartAsync(cancellationToken).ConfigureAwait(false);
            Log.Information("PostgreSQL process started, waiting for readiness...");
            var ready = await WaitForReadinessAsync(runtimePgIsReadyPath, runtimeBinDirectory, cancellationToken)
                .ConfigureAwait(false);

            if (ready)
            {
                Log.Information("=== PostgreSQL Startup Health Check - SUCCESS ===");
                return PostgresStartupHealthCheckResult.Healthy(runtimePostgresPath);
            }
            else
            {
                Log.Error("PostgreSQL did not respond to pg_isready within timeout");
                return PostgresStartupHealthCheckResult.Fail(
                    "PostgreSQL no respondió a pg_isready dentro del tiempo esperado.",
                    runtimePostgresPath);
            }
        }
        catch (InvalidOperationException ex)
        {
            Log.Error(ex, "PostgreSQL portable failed startup validation.");
            return PostgresStartupHealthCheckResult.Fail(ex.Message, runtimePostgresPath);
        }
        catch (TimeoutException ex)
        {
            Log.Error(ex, "PostgreSQL portable readiness timed out.");
            return PostgresStartupHealthCheckResult.Fail(ex.Message, runtimePostgresPath);
        }
        catch (IOException ex)
        {
            Log.Error(ex, "PostgreSQL portable files are not accessible.");
            return PostgresStartupHealthCheckResult.Fail(ex.Message, runtimePostgresPath);
        }
        catch (UnauthorizedAccessException ex)
        {
            Log.Error(ex, "PostgreSQL portable files cannot be accessed.");
            return PostgresStartupHealthCheckResult.Fail(ex.Message, runtimePostgresPath);
        }
    }

    private static async Task<bool> WaitForReadinessAsync(
        string pgIsReadyPath,
        string workingDirectory,
        CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow.AddSeconds(StartupTimeoutSeconds);

        while (DateTime.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await ProbeAsync(pgIsReadyPath, workingDirectory, cancellationToken).ConfigureAwait(false))
                return true;

            await Task.Delay(500, cancellationToken).ConfigureAwait(false);
        }

        return false;
    }

    private static async Task<bool> ProbeAsync(
        string pgIsReadyPath,
        string workingDirectory,
        CancellationToken cancellationToken)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = pgIsReadyPath,
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.StartInfo.ArgumentList.Add("-h");
        process.StartInfo.ArgumentList.Add("127.0.0.1");
        process.StartInfo.ArgumentList.Add("-p");
        process.StartInfo.ArgumentList.Add("5432");
        process.StartInfo.ArgumentList.Add("-q");

        if (!process.Start())
            return false;

        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        return process.ExitCode == 0;
    }
}

public sealed class PostgresStartupHealthCheckResult
{
    private PostgresStartupHealthCheckResult(bool isHealthy, string message, string postgresPath)
    {
        IsHealthy = isHealthy;
        Message = message;
        PostgresPath = postgresPath;
    }

    public bool IsHealthy { get; }
    public string Message { get; }
    public string PostgresPath { get; }

    public static PostgresStartupHealthCheckResult Healthy(string postgresPath) =>
        new(true, "PostgreSQL portable inició correctamente.", postgresPath);

    public static PostgresStartupHealthCheckResult Fail(string message, string postgresPath) =>
        new(false, message, postgresPath);
}
