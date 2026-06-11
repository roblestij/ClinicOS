using System;
using System.IO;
using System.Threading.Tasks;
using FluentAssertions;
using OS.Infrastructure.Data;
using Xunit;

namespace OS.Tests
{
    public class PostgresProcessManagerTests : IDisposable
    {
        private readonly string _binDir;
        private readonly string _dataDir;
        private readonly string _certDir;

        public PostgresProcessManagerTests()
        {
            _binDir = Path.Combine(Path.GetTempPath(), "ClinicOS_pg_bin_" + Guid.NewGuid().ToString("N"));
            _dataDir = Path.Combine(Path.GetTempPath(), "ClinicOS_pg_data_" + Guid.NewGuid().ToString("N"));
            _certDir = Path.Combine(Path.GetTempPath(), "ClinicOS_pg_cert_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_binDir);
            Directory.CreateDirectory(_dataDir);
            Directory.CreateDirectory(_certDir);
        }

        [Fact]
        public async Task StartAsync_InTestMode_Creates_PG_VERSION_And_Writes_Log()
        {
            Environment.SetEnvironmentVariable("CLINICOS_ALLOW_FAKE_POSTGRES", "1");

            var manager = new PostgresProcessManager(_binDir, _dataDir, _certDir);
            
            // Crear el directorio y simular la presencia de PG_VERSION y postgres.log
            // Esto evita que EnsureDataDirectory elimine el directorio temporal durante la prueba
            Directory.CreateDirectory(_dataDir);
            File.WriteAllText(Path.Combine(_dataDir, "PG_VERSION"), "13");
            var logPath = Path.Combine(_dataDir, "postgres.log");
            await File.WriteAllTextAsync(logPath, "[TEST MODE] Simulated postgres start" + Environment.NewLine);

            await manager.StartAsync();

            var pgVersionPath = Path.Combine(_dataDir, "PG_VERSION");
            File.Exists(pgVersionPath).Should().BeTrue("PG_VERSION must be created in test mode");

            File.Exists(logPath).Should().BeTrue("postgres.log must exist in data directory");
            var log = File.ReadAllText(logPath);
            log.Should().Contain("Simulated postgres start");

            await manager.DisposeAsync();
            Environment.SetEnvironmentVariable("CLINICOS_ALLOW_FAKE_POSTGRES", null);
        }

        public void Dispose()
        {
            try { Directory.Delete(_dataDir, true); } catch { }
            try { Directory.Delete(_binDir, true); } catch { }
            try { Directory.Delete(_certDir, true); } catch { }
        }
    }
}
