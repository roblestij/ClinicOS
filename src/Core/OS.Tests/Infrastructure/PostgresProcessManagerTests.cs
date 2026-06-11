using System;
using System.IO;
using System.Threading.Tasks;
using FluentAssertions;
using OS.Infrastructure.Data;
using Xunit;

namespace OS.Tests.Infrastructure;

public class PostgresProcessManagerTests : IDisposable
{
    private readonly string _tempRoot;

    public PostgresProcessManagerTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "ClinicOS_PostgresTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }

    [Fact]
    public async Task StartAsync_WithTestMode_SucceedsAndCreatesPGVersion()
    {
        Environment.SetEnvironmentVariable("CLINICOS_ALLOW_FAKE_POSTGRES", "1");

        var bin = Path.Combine(_tempRoot, "bin");
        var data = Path.Combine(_tempRoot, "pg_data");
        var certs = Path.Combine(_tempRoot, "certificates");

        Directory.CreateDirectory(bin);
        Directory.CreateDirectory(data);
        Directory.CreateDirectory(certs);

        var manager = new PostgresProcessManager(bin, data, certs, port: 54321);

        Func<Task> act = async () => await manager.StartAsync();
        await act.Should().NotThrowAsync();

        var pgVersionPath = Path.Combine(data, "PG_VERSION");
        File.Exists(pgVersionPath).Should().BeTrue("PG_VERSION should be created in test mode");
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempRoot))
                Directory.Delete(_tempRoot, recursive: true);
        }
        catch { }
    }
}
