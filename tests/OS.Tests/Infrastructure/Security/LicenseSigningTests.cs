using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OS.Domain.Interfaces;
using OS.Domain.ValueObjects;
using OS.Infrastructure.Data;
using OS.Infrastructure.Security;
using Xunit;

namespace OS.Tests.Infrastructure.Security;

public class LicenseSigningTests
{
    [Fact]
    public void GeneratedLicense_IsCryptographicallyValid()
    {
        var temp = Path.Combine(Path.GetTempPath(), "clinicos_test", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);

        var pfxPath = Path.Combine(temp, "test-signing.pfx");
        var publicPath = Path.Combine(temp, "test-signing.cer");
        var pfxPassword = "test-pass-123";

        using (var rsa = RSA.Create(2048))
        {
            var req = new CertificateRequest("CN=ClinicOSTest", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
            File.WriteAllBytes(pfxPath, cert.Export(X509ContentType.Pfx, pfxPassword));
            File.WriteAllBytes(publicPath, cert.Export(X509ContentType.Cert));
        }

        // Define deterministic hardware ids
        var cpu = "TESTCPU-UNIT-01";
        var board = "TESTMB-UNIT-01";

        // Compute machine fingerprint the same way as LicenseService.GetMachineFingerprintHash
        var infraHw = new OS.Infrastructure.Security.HardwareId(cpu, board);
        var combined = infraHw.CombinedHash;
        var normalized = ($"ClinicOS|{combined}").ToUpperInvariant();
        var fingerprintBytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        var machineFingerprintHash = Convert.ToHexString(fingerprintBytes);

        // Generate license .key
        var keyJson = LicenseKeyIssuer.CreateMachineBoundKey(
            pfxPath,
            pfxPassword,
            machineFingerprintHash,
            "123456",
            OS.Domain.Enums.LicenseType.Lifetime);

        Assert.False(string.IsNullOrWhiteSpace(keyJson));

        // Parse envelope and verify signature using the public cert
        var envelope = JsonSerializer.Deserialize<LicenseKeyEnvelopeLocal>(keyJson, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(envelope);

        var canonicalPayload = JsonSerializer.Serialize(envelope.Payload, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var payloadBytes = Encoding.UTF8.GetBytes(canonicalPayload);
        var signature = Convert.FromBase64String(envelope.Signature);

        using var pub = new X509Certificate2(publicPath);
        using var rsaPub = pub.GetRSAPublicKey();
        var ok = rsaPub.VerifyData(payloadBytes, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

        Assert.True(ok, "La firma RSA del payload debe ser válida con el certificado público generado.");
    }

    [Fact]
    public async System.Threading.Tasks.Task ImportLicense_EndToEnd_ActivatesAsync()
    {
        var temp = Path.Combine(Path.GetTempPath(), "clinicos_test", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);

        var pfxPath = Path.Combine(temp, "test-signing.pfx");
        var publicPath = Path.Combine(temp, "test-signing.cer");
        var pfxPassword = "test-pass-123";

        using (var rsa = RSA.Create(2048))
        {
            var req = new CertificateRequest("CN=ClinicOSTest", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
            File.WriteAllBytes(pfxPath, cert.Export(X509ContentType.Pfx, pfxPassword));
            File.WriteAllBytes(publicPath, cert.Export(X509ContentType.Cert));
        }

        // set env so LicenseService can find public cert
        Environment.SetEnvironmentVariable("SOFTWAREOS_LICENSE_CERT_PATH", publicPath);

        var cpu = "TESTCPU-UNIT-02";
        var board = "TESTMB-UNIT-02";

        var infraHw = new OS.Infrastructure.Security.HardwareId(cpu, board);
        var combined = infraHw.CombinedHash;
        var normalized = ($"ClinicOS|{combined}").ToUpperInvariant();
        var fingerprintBytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        var machineFingerprintHash = Convert.ToHexString(fingerprintBytes);

        var keyJson = LicenseKeyIssuer.CreateMachineBoundKey(
            pfxPath,
            pfxPassword,
            machineFingerprintHash,
            "123456",
            OS.Domain.Enums.LicenseType.Lifetime);

        var keyPath = Path.Combine(temp, "ClinicOS.key");
        await File.WriteAllTextAsync(keyPath, keyJson).ConfigureAwait(false);

        // Build DI with in-memory EF and a test IServiceScopeFactory
        var services = new ServiceCollection();
        services.AddDbContext<LicenseDbContext>(opts => opts.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        var provider = services.BuildServiceProvider();
        var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        // Test hardware identifier that returns the same CPU/MBoard
        var hw = new TestHardwareIdentifier(cpu, board);

        var licenseService = new LicenseService(hw, scopeFactory);

        // Import license
        var result = await licenseService.ImportLicenseKeyAsync(keyPath, "123456").ConfigureAwait(false);

        Assert.NotNull(result);
        Assert.Equal(OS.Domain.Enums.LicenseStatus.Active, result.Status);
        Assert.Equal(OS.Domain.Enums.DataAccessLevel.ReadWrite, result.AccessLevel);
    }

    private sealed class TestHardwareIdentifier : IHardwareIdentifier
    {
        private readonly string _cpu;
        private readonly string _board;

        public TestHardwareIdentifier(string cpu, string board)
        {
            _cpu = cpu;
            _board = board;
        }

        public System.Threading.Tasks.Task<OS.Domain.ValueObjects.HardwareId> GetHardwareIdAsync()
        {
            return System.Threading.Tasks.Task.FromResult(new OS.Domain.ValueObjects.HardwareId(_cpu, _board));
        }

        public string GetCpuId() => _cpu;

        public string GetMotherboardId() => _board;
    }

    private sealed class LicenseKeyEnvelopeLocal
    {
        public string Version { get; set; } = "1";
        public object Payload { get; set; } = new();
        public string Signature { get; set; } = string.Empty;
    }
}
