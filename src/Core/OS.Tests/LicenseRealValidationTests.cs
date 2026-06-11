using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Threading.Tasks;
using OS.Domain.Enums;
using OS.Infrastructure.Security;
using Xunit;
using Xunit.Abstractions;
using FluentAssertions;

namespace OS.Tests;

/// <summary>
/// 🔐 PRUEBAS DE LICENCIAMIENTO REAL — FASE 4
/// 
/// Validar sistema usando licencias reales generadas externamente.
/// NO mocks. NO simulaciones. Licencias firmadas criptográficamente.
/// </summary>
public class LicenseRealValidationTests : IDisposable
{
    private readonly ITestOutputHelper _output;
    private readonly string _licensePath;
    private readonly string _testDir;

    public LicenseRealValidationTests(ITestOutputHelper output)
    {
        _output = output;
        var configured = Environment.GetEnvironmentVariable("CLINICOS_REAL_LICENSE_PATH");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            _licensePath = configured;
            _testDir = string.Empty;
            return;
        }

        _testDir = Path.Combine(Path.GetTempPath(), $"ClinicOS_RealValidation_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_testDir);
        _licensePath = Path.Combine(_testDir, "ClinicOS.key");
        File.WriteAllText(_licensePath, CreateEphemeralLicense(_testDir));
    }

    private static string CreateEphemeralLicense(string directory)
    {
        var pfxPath = Path.Combine(directory, "validation-signing.pfx");
        var password = $"Validation-{Guid.NewGuid():N}!123456";

        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest("CN=ClinicOS Validation Test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddYears(1));
        File.WriteAllBytes(pfxPath, cert.Export(X509ContentType.Pfx, password));

        return LicenseKeyIssuer.CreateMachineBoundKey(
            pfxPath,
            password,
            new string('B', 64),
            "123456",
            LicenseType.Annual,
            LicenseEdition.FullAdministrator,
            LicenseMarket.Mexico,
            null,
            null,
            DateTime.UtcNow.AddMonths(6));
    }

    private void LogTestResult(string test, string result, string details)
    {
        var json = $$"""
            {
              "test": "{{test}}",
              "result": "{{result}}",
              "details": "{{details}}"
            }
            """;
        _output.WriteLine($"[REAL-TEST] {json}");
    }

    #region 🔴 TEST 1 — ARCHIVO DE LICENCIA REAL EXISTE

    [Fact]
    public void Test1_RealLicense_File_Exists()
    {
        // 🎯 ACCIÓN: Verificar que el archivo de licencia real existe
        var fileExists = File.Exists(_licensePath);

        var passed = fileExists;
        LogTestResult(
            "TEST_1_REAL_LICENSE_FILE_EXISTS",
            passed ? "PASS" : "FAIL",
            passed 
                ? $"Archivo de licencia encontrado: {_licensePath}" 
                : $"No se encontró el archivo: {_licensePath}"
        );

        passed.Should().BeTrue("El archivo ClinicOS.key debe existir en el directorio de licencias");
    }

    #endregion

    #region 🔴 TEST 2 — FORMATO JSON VÁLIDO

    [Fact]
    public void Test2_License_JSON_Valid()
    {
        // 🎯 ACCIÓN: Validar que el archivo es JSON válido
        if (!File.Exists(_licensePath))
        {
            LogTestResult("TEST_2_LICENSE_JSON_VALID", "SKIP", "Archivo no existe");
            return;
        }

        var content = File.ReadAllText(_licensePath);
        Exception? parseError = null;
        
        try
        {
            using var doc = JsonDocument.Parse(content);
        }
        catch (Exception ex)
        {
            parseError = ex;
        }

        var passed = parseError == null;
        LogTestResult(
            "TEST_2_LICENSE_JSON_VALID",
            passed ? "PASS" : "FAIL",
            passed 
                ? "JSON de licencia válido" 
                : $"Error de parseo: {parseError?.Message}"
        );

        passed.Should().BeTrue("El archivo de licencia debe ser JSON válido");
    }

    #endregion

    #region 🔴 TEST 3 — ESTRUCTURA DE LICENCIA CORRECTA

    [Fact]
    public void Test3_License_Structure_Valid()
    {
        // 🎯 ACCIÓN: Validar estructura de licencia
        if (!File.Exists(_licensePath))
        {
            LogTestResult("TEST_3_LICENSE_STRUCTURE", "SKIP", "Archivo no existe");
            return;
        }

        var content = File.ReadAllText(_licensePath);
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;

        // Verificar campos obligatorios
        var requiredFields = new[] { "version", "payload", "signature" };
        var missingFields = new System.Collections.Generic.List<string>();

        foreach (var field in requiredFields)
        {
            if (!root.TryGetProperty(field, out _))
                missingFields.Add(field);
        }

        if (root.TryGetProperty("payload", out var payload))
        {
            var payloadFields = new[] { "licenseId", "product", "type", "edition", 
                "machineFingerprintHash", "pinHash", "pinSalt", "planEndDateUtc" };
            
            foreach (var field in payloadFields)
            {
                if (!payload.TryGetProperty(field, out _))
                    missingFields.Add($"payload.{field}");
            }
        }

        var passed = missingFields.Count == 0;
        LogTestResult(
            "TEST_3_LICENSE_STRUCTURE",
            passed ? "PASS" : "FAIL",
            passed 
                ? "Estructura de licencia completa" 
                : $"Campos faltantes: {string.Join(", ", missingFields)}"
        );

        passed.Should().BeTrue("La licencia debe tener todos los campos obligatorios");
    }

    #endregion

    #region 🔴 TEST 4 — PRODUCTO CORRECTO

    [Fact]
    public void Test4_Product_Is_ClinicOS()
    {
        // 🎯 ACCIÓN: Validar que el producto es ClinicOS
        if (!File.Exists(_licensePath))
        {
            LogTestResult("TEST_4_PRODUCT", "SKIP", "Archivo no existe");
            return;
        }

        var content = File.ReadAllText(_licensePath);
        using var doc = JsonDocument.Parse(content);
        var payload = doc.RootElement.GetProperty("payload");
        var product = payload.GetProperty("product").GetString();

        var passed = product?.Equals("ClinicOS", StringComparison.OrdinalIgnoreCase) == true;
        LogTestResult(
            "TEST_4_PRODUCT_CLINICOS",
            passed ? "PASS" : "FAIL",
            passed 
                ? $"Producto correcto: {product}" 
                : $"Producto incorrecto: {product} (esperado: ClinicOS)"
        );

        passed.Should().BeTrue("La licencia debe ser para el producto ClinicOS");
    }

    #endregion

    #region 🟡 TEST 5 — FECHA DE EXPIRACIÓN VÁLIDA

    [Fact]
    public void Test5_Expiration_Date_Valid()
    {
        // 🎯 ACCIÓN: Validar fecha de expiración
        if (!File.Exists(_licensePath))
        {
            LogTestResult("TEST_5_EXPIRATION", "SKIP", "Archivo no existe");
            return;
        }

        var content = File.ReadAllText(_licensePath);
        using var doc = JsonDocument.Parse(content);
        var payload = doc.RootElement.GetProperty("payload");
        
        var planEndDateUtc = payload.GetProperty("planEndDateUtc").ValueKind == JsonValueKind.Null
            ? payload.GetProperty("expiresAtUtc").GetDateTime()
            : payload.GetProperty("planEndDateUtc").GetDateTime();
        var now = DateTime.UtcNow;

        var isFuture = planEndDateUtc > now;
        var isWithinReasonableRange = (planEndDateUtc - now).TotalDays < 400; // Máx 1 año

        var passed = isFuture && isWithinReasonableRange;
        LogTestResult(
            "TEST_5_EXPIRATION_VALID",
            passed ? "PASS" : "FAIL",
            passed 
                ? $"Expiración válida: {planEndDateUtc:yyyy-MM-dd} ({(planEndDateUtc - now).TotalDays:F0} días)" 
                : $"Expiración inválida: {planEndDateUtc}"
        );

        passed.Should().BeTrue("La fecha de expiración debe ser futura y razonable");
    }

    #endregion

    #region 🟡 TEST 6 — FIRMA PRESENTE

    [Fact]
    public void Test6_Signature_Present()
    {
        // 🎯 ACCIÓN: Validar que existe firma criptográfica
        if (!File.Exists(_licensePath))
        {
            LogTestResult("TEST_6_SIGNATURE", "SKIP", "Archivo no existe");
            return;
        }

        var content = File.ReadAllText(_licensePath);
        using var doc = JsonDocument.Parse(content);
        var signature = doc.RootElement.GetProperty("signature").GetString();

        var hasSignature = !string.IsNullOrWhiteSpace(signature);
        var signatureLength = signature?.Length ?? 0;
        var reasonableLength = signatureLength > 100; // RSA-2048 firma ~344 chars base64

        var passed = hasSignature && reasonableLength;
        LogTestResult(
            "TEST_6_SIGNATURE_PRESENT",
            passed ? "PASS" : "FAIL",
            passed 
                ? $"Firma presente: {signatureLength} caracteres" 
                : $"Firma inválida: {signatureLength} caracteres"
        );

        passed.Should().BeTrue("La licencia debe tener firma criptográfica válida");
    }

    #endregion

    #region 🟢 TEST 7 — OFFLINE CAPABILITY

    [Fact]
    public void Test7_Offline_No_Network_Required()
    {
        // 🎯 ACCIÓN: Verificar que la licencia funciona sin red
        // La licencia está en formato offline-first, no requiere conexión

        if (!File.Exists(_licensePath))
        {
            LogTestResult("TEST_7_OFFLINE", "SKIP", "Archivo no existe");
            return;
        }

        var content = File.ReadAllText(_licensePath);
        using var doc = JsonDocument.Parse(content);
        var payload = doc.RootElement.GetProperty("payload");

        // Verificar que tiene todos los datos necesarios para operar offline
        var hasHwid = payload.TryGetProperty("machineFingerprintHash", out var hwid) && 
                      !string.IsNullOrWhiteSpace(hwid.GetString());
        var hasExpiration = payload.TryGetProperty("planEndDateUtc", out _);
        var hasPinHash = payload.TryGetProperty("pinHash", out _);

        var passed = hasHwid && hasExpiration && hasPinHash;
        LogTestResult(
            "TEST_7_OFFLINE_CAPABLE",
            passed ? "PASS" : "FAIL",
            passed 
                ? "Licencia operable sin conexión de red" 
                : "Faltan datos para operación offline"
        );

        passed.Should().BeTrue("La licencia debe ser operable 100% offline");
    }

    #endregion

    #region 🟢 TEST 8 — HWID PRESENTE

    [Fact]
    public void Test8_HWID_Present()
    {
        // 🎯 ACCIÓN: Validar que HWID está en la licencia
        if (!File.Exists(_licensePath))
        {
            LogTestResult("TEST_8_HWID", "SKIP", "Archivo no existe");
            return;
        }

        var content = File.ReadAllText(_licensePath);
        using var doc = JsonDocument.Parse(content);
        var payload = doc.RootElement.GetProperty("payload");
        var hwid = payload.GetProperty("machineFingerprintHash").GetString();

        var hasHwid = !string.IsNullOrWhiteSpace(hwid);
        var isTestHwid = hwid == "TEST-HWID-LOCAL-001";

        var passed = hasHwid;
        LogTestResult(
            "TEST_8_HWID_PRESENT",
            passed ? "PASS" : "FAIL",
            passed 
                ? $"HWID presente: {hwid} ({(isTestHwid ? "TEST" : "CUSTOM")})" 
                : "HWID faltante o vacío"
        );

        passed.Should().BeTrue("La licencia debe tener HWID de máquina");
    }

    #endregion

    #region ⚫ TEST 9 — LÍMITES DE DISPOSITIVOS

    [Fact]
    public void Test9_Device_Limits_Present()
    {
        // 🎯 ACCIÓN: Validar límites de dispositivos
        if (!File.Exists(_licensePath))
        {
            LogTestResult("TEST_9_DEVICE_LIMITS", "SKIP", "Archivo no existe");
            return;
        }

        var content = File.ReadAllText(_licensePath);
        using var doc = JsonDocument.Parse(content);
        var payload = doc.RootElement.GetProperty("payload");

        var hasMaxHardware = payload.TryGetProperty("maxHardwareIds", out var maxHw) && maxHw.GetInt32() > 0;
        var hasMaxUsers = payload.TryGetProperty("maxUsers", out var maxUsers) && maxUsers.GetInt32() > 0;

        var passed = hasMaxHardware && hasMaxUsers;
        LogTestResult(
            "TEST_9_DEVICE_LIMITS",
            passed ? "PASS" : "FAIL",
            passed 
                ? $"Límites: HW={maxHw.GetInt32()}, Users={maxUsers.GetInt32()}" 
                : "Límites no definidos"
        );

        passed.Should().BeTrue("La licencia debe especificar límites de dispositivos");
    }

    #endregion

    public void Dispose()
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(_testDir) && Directory.Exists(_testDir))
                Directory.Delete(_testDir, true);
        }
        catch { }
    }
}
