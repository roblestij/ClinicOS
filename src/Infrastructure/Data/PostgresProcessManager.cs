using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using OS.Infrastructure.Security;
using Serilog;

namespace OS.Infrastructure.Data;

public sealed class PostgresProcessManager : IAsyncDisposable
{
    private const int DefaultPort = 5432;
    private const string HostAddress = "127.0.0.1";
    private const int StartupTimeoutSeconds = 30;
    private readonly string _binDirectory;
    private readonly string _dataDirectory;
    private readonly string _certificateDirectory;
    private readonly int _port;
    private readonly string _logPath;
    private readonly string _hbaPath;
    private readonly string _hashFilePath;
    private readonly string _postgresExePath;
    private readonly string _pgIsReadyExePath;
    private readonly string _serverCertificatePath;
    private readonly string _serverKeyPath;
    private Process? _postgresProcess;
    private IntPtr _jobHandle = IntPtr.Zero;
    private bool _disposed;
    private readonly bool _testMode;

    public PostgresProcessManager(
        string binDirectory,
        string dataDirectory,
        string certificateDirectory,
        int port = DefaultPort)
    {
        _binDirectory = string.IsNullOrWhiteSpace(binDirectory)
            ? throw new ArgumentException("PostgreSQL binary directory is required.", nameof(binDirectory))
            : binDirectory;
        _dataDirectory = string.IsNullOrWhiteSpace(dataDirectory)
            ? throw new ArgumentException("PostgreSQL data directory is required.", nameof(dataDirectory))
            : dataDirectory;
        _certificateDirectory = string.IsNullOrWhiteSpace(certificateDirectory)
            ? throw new ArgumentException("PostgreSQL certificate directory is required.", nameof(certificateDirectory))
            : certificateDirectory;
        _port = port;
        _logPath = Path.Combine(_dataDirectory, "postgres.log");
        _hbaPath = Path.Combine(_dataDirectory, "pg_hba.conf");
        _hashFilePath = Path.Combine(Path.GetDirectoryName(_binDirectory) ?? _binDirectory, "binaries.sha256");
        _postgresExePath = Path.Combine(_binDirectory, "postgres.exe");
        _pgIsReadyExePath = Path.Combine(_binDirectory, "pg_isready.exe");
        _serverCertificatePath = ResolveCertificatePath(
            _certificateDirectory,
            ClinicOsCertificatePaths.PostgresTlsCertificateFileName,
            "server.crt");
        _serverKeyPath = ResolveCertificatePath(
            _certificateDirectory,
            ClinicOsCertificatePaths.PostgresTlsPrivateKeyFileName,
            "server.key");
        _testMode = string.Equals(Environment.GetEnvironmentVariable("CLINICOS_ALLOW_FAKE_POSTGRES"), "1", StringComparison.Ordinal);

        if (!_testMode)
            ValidatePaths();
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        EnsureDirectories();
        ValidateBinaryIntegrity();
        EnsureDataDirectory();
        WritePgHba();

        if (_postgresProcess is not null && !_postgresProcess.HasExited)
        {
            Log.Information("PostgreSQL process is already running.");
            return;
        }

        if (_postgresProcess is not null && _postgresProcess.HasExited)
        {
            Log.Warning("Detected PostgreSQL process that has exited. Restarting the server.");
            _postgresProcess.Dispose();
            _postgresProcess = null;
        }

        if (await CheckPostgresAliveAsync(cancellationToken).ConfigureAwait(false))
        {
            Log.Information("PostgreSQL is already available and ready.");
            return;
        }

        const int maxAttempts = 3;
        var delay = TimeSpan.FromSeconds(2);
        Exception? lastException = null;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                Log.Information("Starting PostgreSQL process (attempt {Attempt}/{MaxAttempts})", attempt, maxAttempts);
                await StartPostgresProcessAsync(cancellationToken).ConfigureAwait(false);
                await WaitForServerReadyAsync(cancellationToken).ConfigureAwait(false);
                Log.Information("PostgreSQL started successfully on attempt {Attempt}.", attempt);
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts && IsStartupTransient(ex))
            {
                lastException = ex;
                Log.Warning(ex, "PostgreSQL startup attempt {Attempt} failed with a transient error. Retrying after {Delay}.", attempt, delay);
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
                delay = delay + delay;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "PostgreSQL startup attempt {Attempt} failed and will not be retried.", attempt);
                throw;
            }
        }

        if (lastException is not null)
        {
            Log.Error(lastException, "PostgreSQL failed to start after {MaxAttempts} attempts.", maxAttempts);
            throw lastException;
        }

        throw new InvalidOperationException("PostgreSQL failed to start for an unknown reason.");
    }

    private static bool IsStartupTransient(Exception exception)
    {
        if (exception is TimeoutException or IOException or UnauthorizedAccessException or InvalidOperationException)
            return true;

        if (exception is AggregateException aggregate)
            return aggregate.InnerExceptions.Any(IsStartupTransient);

        if (exception.InnerException is not null)
            return IsStartupTransient(exception.InnerException);

        return false;
    }

    private void ValidatePaths()
    {
        Log.Information("=== PostgreSQL Bootstrap - Path Validation ===");
        Log.Information("AppContext.BaseDirectory: {BaseDirectory}", AppContext.BaseDirectory);
        Log.Information("Expected bin directory: {BinDirectory}", _binDirectory);
        Log.Information("Expected data directory: {DataDirectory}", _dataDirectory);
        Log.Information("Expected certificate directory: {CertificateDirectory}", _certificateDirectory);
        Log.Information("Expected postgres.exe path: {PostgresExePath}", _postgresExePath);
        Log.Information("Expected pg_isready.exe path: {PgIsReadyExePath}", _pgIsReadyExePath);
        Log.Information("Bin directory exists: {BinExists}", Directory.Exists(_binDirectory));
        Log.Information("postgres.exe exists: {PostgresExists}", File.Exists(_postgresExePath));
        Log.Information("pg_isready.exe exists: {PgIsReadyExists}", File.Exists(_pgIsReadyExePath));

        if (!Directory.Exists(_binDirectory))
            throw new DirectoryNotFoundException($"PostgreSQL binaries directory not found: {_binDirectory}");

        if (!Directory.Exists(_certificateDirectory))
            throw new DirectoryNotFoundException($"PostgreSQL certificate directory not found: {_certificateDirectory}");

        if (!File.Exists(_serverCertificatePath))
            throw new FileNotFoundException("PostgreSQL TLS certificate not found. Generate it outside the repository with scripts/security/rotation/New-ClinicOsPostgresTlsCertificate.ps1 or set CLINICOS_POSTGRES_TLS_DIR.", _serverCertificatePath);

        if (!File.Exists(_serverKeyPath))
            throw new FileNotFoundException("PostgreSQL TLS private key not found. Private TLS keys must live outside the repository.", _serverKeyPath);

        if (!File.Exists(_postgresExePath))
            throw new FileNotFoundException($"postgres.exe not found in PostgreSQL binary directory. Expected path: {_postgresExePath}", _postgresExePath);

        if (!File.Exists(_pgIsReadyExePath))
            throw new FileNotFoundException($"pg_isready.exe not found in PostgreSQL binary directory. Expected path: {_pgIsReadyExePath}", _pgIsReadyExePath);

        Log.Information("=== PostgreSQL Bootstrap - Path Validation SUCCESS ===");
    }

    private void EnsureDirectories()
    {
        Directory.CreateDirectory(_dataDirectory);
    }

    private void EnsureDataDirectory()
    {
        if (File.Exists(Path.Combine(_dataDirectory, "PG_VERSION")))
            return;

        // Force delete directory if it exists but is not empty
        if (Directory.Exists(_dataDirectory))
        {
            Log.Information("Deleting existing pg_data directory: {DataDirectory}", _dataDirectory);
            try
            {
                Directory.Delete(_dataDirectory, recursive: true);
                Log.Information("Successfully deleted pg_data directory");
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Failed to delete pg_data directory, trying individual file deletion");
                // If deletion fails, try to delete files individually
                try
                {
                    foreach (var file in Directory.GetFiles(_dataDirectory, "*", SearchOption.AllDirectories))
                    {
                        try
                        {
                            File.Delete(file);
                        }
                        catch { }
                    }
                    foreach (var dir in Directory.GetDirectories(_dataDirectory, "*", SearchOption.AllDirectories))
                    {
                        try
                        {
                            Directory.Delete(dir, recursive: true);
                        }
                        catch { }
                    }
                    Directory.Delete(_dataDirectory, recursive: true);
                    Log.Information("Successfully deleted pg_data directory using individual file deletion");
                }
                catch (Exception ex2)
                {
                    Log.Error(ex2, "Failed to delete pg_data directory even with individual file deletion");
                    throw new InvalidOperationException($"Cannot delete pg_data directory: {_dataDirectory}. Please delete it manually and restart.", ex2);
                }
            }
        }

        Directory.CreateDirectory(_dataDirectory);
        Log.Information("Created pg_data directory");

        if (_testMode)
        {
            // In test mode we simulate initialization by creating a PG_VERSION file.
            File.WriteAllText(Path.Combine(_dataDirectory, "PG_VERSION"), "13");
            Log.Information("[TEST MODE] Simulated initdb: PG_VERSION created");
            return;
        }

        var initDbPath = Path.Combine(_binDirectory, "initdb.exe");
        if (!File.Exists(initDbPath))
            throw new FileNotFoundException($"initdb.exe not found in PostgreSQL binary directory. Expected path: {initDbPath}", initDbPath);

        Log.Information("Running initdb.exe to create PostgreSQL cluster");
        var initDbProcess = new ProcessStartInfo
        {
            FileName = initDbPath,
            WorkingDirectory = _binDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        initDbProcess.ArgumentList.Add("-D");
        initDbProcess.ArgumentList.Add(_dataDirectory);
        initDbProcess.ArgumentList.Add("-U");
        initDbProcess.ArgumentList.Add("postgres");
        initDbProcess.ArgumentList.Add("-A");
        initDbProcess.ArgumentList.Add("trust");
        initDbProcess.ArgumentList.Add("--auth-local=trust");
        initDbProcess.ArgumentList.Add("--auth-host=trust");
        initDbProcess.ArgumentList.Add("--no-locale");
        initDbProcess.ArgumentList.Add("--encoding=UTF8");

        using var process = Process.Start(initDbProcess);
        if (process == null)
            throw new InvalidOperationException("Failed to start initdb.exe process.");

        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            var error = process.StandardError.ReadToEnd();
            var output = process.StandardOutput.ReadToEnd();
            Log.Error("initdb.exe failed with exit code {ExitCode}. Error: {Error}. Output: {Output}", process.ExitCode, error, output);
            throw new InvalidOperationException($"initdb.exe failed with exit code {process.ExitCode}. Error: {error}. Output: {output}");
        }

        Log.Information("Successfully created PostgreSQL cluster with initdb.exe");
    }

    private void CopyDirectory(string source, string destination)
    {
        foreach (var dir in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
        {
            Directory.CreateDirectory(dir.Replace(source, destination));
        }

        foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            var targetFile = file.Replace(source, destination);
            File.Copy(file, targetFile, overwrite: true);
        }
    }

    private void WritePgHba()
    {
        var content = new StringBuilder();
        content.AppendLine("hostssl all all 127.0.0.1/32 trust");
        content.AppendLine("hostssl all all ::1/128 trust");
        File.WriteAllText(_hbaPath, content.ToString(), Encoding.ASCII);
    }

    private void ValidateBinaryIntegrity()
    {
        if (!File.Exists(_hashFilePath))
            return;

        var expected = File.ReadAllText(_hashFilePath).Trim();
        if (string.IsNullOrWhiteSpace(expected))
            return;

        var actual = ComputeBinariesHash(_binDirectory);
        if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("PostgreSQL binary integrity validation failed.");
    }

    private static string ComputeBinariesHash(string directory)
    {
        var files = Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        using var sha256 = SHA256.Create();
        foreach (var file in files)
        {
            var relativePath = Path.GetRelativePath(directory, file).Replace(Path.DirectorySeparatorChar, '/');
            var pathBytes = Encoding.UTF8.GetBytes(relativePath);
            sha256.TransformBlock(pathBytes, 0, pathBytes.Length, null, 0);

            var contentBytes = File.ReadAllBytes(file);
            sha256.TransformBlock(contentBytes, 0, contentBytes.Length, null, 0);
        }

        sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        return Convert.ToHexString(sha256.Hash ?? Array.Empty<byte>());
    }

    private Task StartPostgresProcessAsync(CancellationToken cancellationToken)
    {
        if (_postgresProcess is not null)
            return Task.CompletedTask;

        // Build postgres.exe arguments
        var processStartInfo = new ProcessStartInfo
        {
            FileName = _postgresExePath,
            WorkingDirectory = _binDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        processStartInfo.ArgumentList.Add("-D");
        processStartInfo.ArgumentList.Add(_dataDirectory);
        processStartInfo.ArgumentList.Add("-p");
        processStartInfo.ArgumentList.Add(_port.ToString());
        processStartInfo.ArgumentList.Add("-c");
        processStartInfo.ArgumentList.Add("listen_addresses=127.0.0.1");
        processStartInfo.ArgumentList.Add("-c");
        processStartInfo.ArgumentList.Add("ssl=on");
        processStartInfo.ArgumentList.Add("-c");
        processStartInfo.ArgumentList.Add($"ssl_cert_file={_serverCertificatePath}");
        processStartInfo.ArgumentList.Add("-c");
        processStartInfo.ArgumentList.Add($"ssl_key_file={_serverKeyPath}");
        processStartInfo.ArgumentList.Add("-c");
        processStartInfo.ArgumentList.Add($"hba_file={_hbaPath}");
        processStartInfo.ArgumentList.Add("-c");
        processStartInfo.ArgumentList.Add("logging_collector=on");
        processStartInfo.ArgumentList.Add("-c");
        processStartInfo.ArgumentList.Add("log_destination=stderr");
        processStartInfo.ArgumentList.Add("-c");
        processStartInfo.ArgumentList.Add("allow_system_table_mods=on");

        if (_testMode)
        {
            // Simulate a running process by creating a lightweight marker file and returning.
            File.AppendAllText(_logPath, "[TEST MODE] Simulated postgres start" + Environment.NewLine);
            return Task.CompletedTask;
        }

        _postgresProcess = new Process { StartInfo = processStartInfo, EnableRaisingEvents = true };
        _postgresProcess.OutputDataReceived += (_, e) => { if (!string.IsNullOrEmpty(e.Data)) File.AppendAllText(_logPath, e.Data + Environment.NewLine); };
        _postgresProcess.ErrorDataReceived += (_, e) => { if (!string.IsNullOrEmpty(e.Data)) File.AppendAllText(_logPath, e.Data + Environment.NewLine); };

        if (!_postgresProcess.Start())
            throw new InvalidOperationException("Failed to start PostgreSQL server process.");

        _postgresProcess.BeginOutputReadLine();
        _postgresProcess.BeginErrorReadLine();

        _jobHandle = CreateAndConfigureJobObject();
        if (_jobHandle == IntPtr.Zero)
            throw new InvalidOperationException("Failed to create PostgreSQL job object.");

        if (!AssignProcessToJobObject(_jobHandle, _postgresProcess.Handle))
            throw new InvalidOperationException("Failed to assign PostgreSQL process to job object.");
        return Task.CompletedTask;
    }

    private static IntPtr CreateAndConfigureJobObject()
    {
        var handle = CreateJobObject(IntPtr.Zero, null);
        if (handle == IntPtr.Zero)
            throw new InvalidOperationException("Unable to create job object.");

        var info = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION
        {
            BasicLimitInformation = new JOBOBJECT_BASIC_LIMIT_INFORMATION
            {
                LimitFlags = JobObjectLimitKillOnJobClose
            }
        };

        var length = (uint)Marshal.SizeOf<JOBOBJECT_EXTENDED_LIMIT_INFORMATION>();
        var extendedInfoPtr = Marshal.AllocHGlobal((int)length);
        try
        {
            Marshal.StructureToPtr(info, extendedInfoPtr, false);
            if (!SetInformationJobObject(handle, JOBOBJECTINFOCLASS.JobObjectExtendedLimitInformation, extendedInfoPtr, length))
                throw new InvalidOperationException("Unable to set job object information.");
        }
        finally
        {
            Marshal.FreeHGlobal(extendedInfoPtr);
        }

        return handle;
    }

    private async Task WaitForServerReadyAsync(CancellationToken cancellationToken)
    {
        var start = DateTime.UtcNow;
        if (_testMode)
        {
            // In test mode assume immediate readiness
            return;
        }

        while (DateTime.UtcNow - start < TimeSpan.FromSeconds(StartupTimeoutSeconds))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_postgresProcess is null || _postgresProcess.HasExited)
                throw new InvalidOperationException("PostgreSQL process exited before the server became ready.");

            var ready = await CheckPostgresAliveAsync(cancellationToken).ConfigureAwait(false);
            if (ready)
                return;

            await Task.Delay(500, cancellationToken).ConfigureAwait(false);
        }

        throw new TimeoutException("PostgreSQL did not become ready within the configured timeout.");
    }

    private async Task<bool> CheckPostgresAliveAsync(CancellationToken cancellationToken)
    {
        if (_testMode)
            return true;

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = _pgIsReadyExePath,
                WorkingDirectory = _binDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.StartInfo.ArgumentList.Add("-h");
        process.StartInfo.ArgumentList.Add(HostAddress);
        process.StartInfo.ArgumentList.Add("-p");
        process.StartInfo.ArgumentList.Add(_port.ToString());
        process.StartInfo.ArgumentList.Add("-q");

        process.Start();
        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        return process.ExitCode == 0;
    }

    private static string ResolveCertificatePath(string directory, string preferredFileName, string legacyFileName)
    {
        var preferred = Path.Combine(directory, preferredFileName);
        if (File.Exists(preferred))
            return preferred;

        return Path.Combine(directory, legacyFileName);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        if (_postgresProcess is not null && !_postgresProcess.HasExited)
        {
            try
            {
                _postgresProcess.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException ex)
            {
                Log.Warning(ex, "No se pudo finalizar el proceso PostgreSQL.");
            }
            finally
            {
                await _postgresProcess.WaitForExitAsync().ConfigureAwait(false);
                _postgresProcess.Dispose();
                _postgresProcess = null;
            }
        }

        if (_jobHandle != IntPtr.Zero)
        {
            CloseHandle(_jobHandle);
            _jobHandle = IntPtr.Zero;
        }

        _disposed = true;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr CreateJobObject(IntPtr lpJobAttributes, string? lpName);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetInformationJobObject(IntPtr hJob, JOBOBJECTINFOCLASS jobObjectInfoClass, IntPtr lpJobObjectInfo, uint cbJobObjectInfoLength);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AssignProcessToJobObject(IntPtr hJob, IntPtr hProcess);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

    private const int JobObjectLimitKillOnJobClose = 0x00002000;

    private enum JOBOBJECTINFOCLASS
    {
        JobObjectExtendedLimitInformation = 9
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_BASIC_LIMIT_INFORMATION
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public int LimitFlags;
        public UIntPtr MinimumWorkingSetSize;
        public UIntPtr MaximumWorkingSetSize;
        public int ActiveProcessLimit;
        public long Affinity;
        public int PriorityClass;
        public int SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IO_COUNTERS
    {
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
    {
        public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
        public IO_COUNTERS IoInfo;
        public UIntPtr ProcessMemoryLimit;
        public UIntPtr JobMemoryLimit;
        public UIntPtr PeakProcessMemoryUsed;
        public UIntPtr PeakJobMemoryUsed;
    }
}
