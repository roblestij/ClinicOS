using System.Diagnostics.CodeAnalysis;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OS.Domain.Entities;
using OS.Domain.Enums;
using OS.Domain.Interfaces;
using OS.Infrastructure.Data;
using Serilog;

namespace OS.Infrastructure.Security;

[SupportedOSPlatform("windows")]
public sealed class LicenseService : ILicenseService, IRuntimeAccessPolicy
{
    private const string LicenseFileName = "ClinicOS.key";
    private const string PendingLicenseFileName = "ClinicOS.pending.key";
    private const string StateFileName = "license.state";
    private const int ClockSkewGraceMinutes = 10;
    private LicenseInfo? _pendingLicense;
    private readonly IHardwareIdentifier _hardwareIdentifier;
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly string _licenseDirectory;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false,
        Converters = { new JsonStringEnumConverter() }
    };

    public LicenseService(IHardwareIdentifier hardwareIdentifier, IServiceScopeFactory serviceScopeFactory)
    {
        _hardwareIdentifier = hardwareIdentifier;
        _serviceScopeFactory = serviceScopeFactory;
        var configuredLicenseDirectory = Environment.GetEnvironmentVariable("CLINICOS_LICENSE_DIR");
        if (string.IsNullOrWhiteSpace(configuredLicenseDirectory))
        {
            configuredLicenseDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "SoftwareOS",
                "ClinicOS",
                "Licensing");
        }
        _licenseDirectory = configuredLicenseDirectory;
        Directory.CreateDirectory(_licenseDirectory);
        Current = CreateMissingLicense("No se encontro un archivo ClinicOS.key valido para esta maquina.");
    }

    public LicenseInfo Current { get; private set; }

    public bool IsReadOnly => !Current.CanWrite || Current.Status == LicenseStatus.Expired || Current.Status == LicenseStatus.Revoked;

    public SystemAccessState AccessState => IsReadOnly ? SystemAccessState.ReadOnly : SystemAccessState.Active;

    public bool IsClockTampered => DetectClockTampering();

    public string Reason => Current.StatusReason;

    public string GetLicenseDirectory() => _licenseDirectory;

    public string GetMachineFingerprintHash()
    {
        var cpuId = _hardwareIdentifier.GetCpuId();
        var motherboardId = _hardwareIdentifier.GetMotherboardId();
        var hardwareId = new HardwareId(cpuId, motherboardId);

        using var sha = SHA256.Create();
        var normalized = $"ClinicOS|{hardwareId.CombinedHash}".ToUpperInvariant();
        return Convert.ToHexString(sha.ComputeHash(Encoding.UTF8.GetBytes(normalized)));
    }

    public async Task<LicenseInfo> ValidateCurrentMachineAsync(string? pin = null)
    {
        var keyPath = Path.Combine(_licenseDirectory, LicenseFileName);
        if (!File.Exists(keyPath))
        {
            Current = CreateMissingLicense($"Instale un archivo {LicenseFileName} en {_licenseDirectory}.");
            return Current;
        }

        var envelope = await ReadEnvelopeAsync(keyPath).ConfigureAwait(false);
        Current = ValidateEnvelope(envelope, pin);
        
        // FASE 3.1 — Verificar y activar licencia pendiente si la actual expiró
        if (!Current.CanWrite)
        {
            await CheckAndActivatePendingLicenseAsync(pin ?? string.Empty).ConfigureAwait(false);
        }
        
        if (Current.CanWrite)
        {
            Current = await ApplyHardwareLimitAsync(Current).ConfigureAwait(false);
            try
            {
                using var scope = _serviceScopeFactory.CreateScope();
                var guard = scope.ServiceProvider.GetService<ILicenseHardwareGuardService>();
                if (guard is not null)
                    await guard.EnsureNoSilentHardwareSubstitutionAsync(GetMachineFingerprintHash()).ConfigureAwait(false);
            }
            catch (InvalidOperationException)
            {
                Current = CreateReadOnly(LicenseStatus.HardwareMismatch, "Sustitución de HWID no autorizada.");
            }
        }

        PersistTrustedRun(Current);
        return Current;
    }

    public async Task<LicenseInfo> ImportLicenseKeyAsync(string keyFilePath, string pin)
    {
        if (!File.Exists(keyFilePath))
            throw new FileNotFoundException("No se encontro el archivo .key indicado.", keyFilePath);

        var envelope = await ReadEnvelopeAsync(keyFilePath).ConfigureAwait(false);
        var validatedLicense = ValidateEnvelope(envelope, pin);

        if (!validatedLicense.CanWrite)
            return validatedLicense;

        var destination = Path.Combine(_licenseDirectory, LicenseFileName);
        if (!PathsEqual(keyFilePath, destination))
            File.Copy(keyFilePath, destination, overwrite: true);
        return await ValidateCurrentMachineAsync(pin).ConfigureAwait(false);
    }

    public void DemandWriteAccess()
    {
        if (!Current.CanWrite)
            throw new InvalidOperationException($"Modo Solo Lectura activo: {Current.StatusReason}");
    }

    private LicenseInfo ValidateEnvelope(LicenseKeyEnvelope envelope, string? pin)
    {
        if (!VerifySignature(envelope))
            return CreateReadOnly(LicenseStatus.InvalidSignature, "La firma digital del archivo .key no es valida.");

        if (!string.Equals(envelope.Payload.Product, "ClinicOS", StringComparison.OrdinalIgnoreCase))
            return CreateReadOnly(LicenseStatus.InvalidSignature, "La licencia no pertenece a ClinicOS.");

        if (!string.Equals(envelope.Payload.TypeCode, ToTypeCode(envelope.Payload.Type), StringComparison.Ordinal))
            return CreateReadOnly(LicenseStatus.InvalidSignature, "El codigo de tipo de licencia no coincide con el payload firmado.");

        if (envelope.Payload.MembershipLevel != ToMembershipLevel(envelope.Payload.Edition))
            return CreateReadOnly(LicenseStatus.InvalidSignature, "El nivel de membresia no coincide con la edicion firmada de la licencia.");

        if (envelope.Payload.MaxHardwareIds != MaxHardwareIds(envelope.Payload.Edition))
            return CreateReadOnly(LicenseStatus.InvalidSignature, "El limite MaxHwidLimit no coincide con la edicion firmada de la licencia.");

        var machineHash = GetMachineFingerprintHash();
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(envelope.Payload.MachineFingerprintHash),
                Encoding.UTF8.GetBytes(machineHash)))
        {
            return CreateReadOnly(LicenseStatus.HardwareMismatch, "El archivo .key pertenece a otra maquina.");
        }

        if (string.IsNullOrWhiteSpace(envelope.Payload.PinHash) || string.IsNullOrWhiteSpace(envelope.Payload.PinSalt))
            return CreateReadOnly(LicenseStatus.InvalidSignature, "La licencia no incluye NIP; emision no autorizada.");

        if (string.IsNullOrWhiteSpace(pin))
            return CreateReadOnly(LicenseStatus.InvalidPin, "El NIP es obligatorio para activar esta licencia.");

        if (!VerifyPin(pin, envelope.Payload.PinHash, envelope.Payload.PinSalt))
            return CreateReadOnly(LicenseStatus.InvalidPin, "El NIP minimo de 6 digitos no coincide con la licencia.");

        var now = DateTime.UtcNow;
        var lastTrustedRun = ReadLastTrustedRunUtc();
        if (lastTrustedRun.HasValue && now.AddMinutes(ClockSkewGraceMinutes) < lastTrustedRun.Value)
        {
            return CreateReadOnly(
                LicenseStatus.ClockTampered,
                $"Se detecto retroceso del reloj del sistema. Ultima ejecucion confiable: {lastTrustedRun.Value:O}.");
        }

        if (envelope.Payload.Revoked)
            return CreateReadOnly(LicenseStatus.Revoked, "La licencia fue marcada como revocada.");

        var expiresAt = ComputeExpiration(envelope.Payload);
        if (expiresAt.HasValue && now > expiresAt.Value)
        {
            // Solo modo lectura al vencer, no bloqueo
            return new LicenseInfo
            {
                LicenseId = envelope.Payload.LicenseId,
                Product = envelope.Payload.Product,
                Type = envelope.Payload.Type,
                Edition = envelope.Payload.Edition,
                MembershipLevel = envelope.Payload.MembershipLevel,
                Market = envelope.Payload.Market,
                Status = LicenseStatus.Expired,
                AccessLevel = DataAccessLevel.ReadOnly,
                MachineFingerprintHash = machineHash,
                MaxHardwareIds = envelope.Payload.MaxHardwareIds,
                MaxAdmins = envelope.Payload.MaxAdmins,
                MaxSubAdmins = envelope.Payload.MaxSubAdmins,
                MaxUsers = envelope.Payload.MaxUsers,
                IssuedAtUtc = envelope.Payload.IssuedAtUtc,
                PlanStartDateUtc = envelope.Payload.PlanStartDateUtc ?? envelope.Payload.IssuedAtUtc,
                ExpiresAtUtc = expiresAt,
                PlanEndDateUtc = expiresAt,
                LastValidatedUtc = now,
                LastTrustedRunUtc = Max(now, lastTrustedRun ?? now),
                StatusReason = $"Licencia expirada el {expiresAt.Value:O}. Modo solo lectura activo."
            };
        }

        return new LicenseInfo
        {
            LicenseId = envelope.Payload.LicenseId,
            Product = envelope.Payload.Product,
            Type = envelope.Payload.Type,
            Edition = envelope.Payload.Edition,
            MembershipLevel = envelope.Payload.MembershipLevel,
            Market = envelope.Payload.Market,
            Status = LicenseStatus.Active,
            AccessLevel = DataAccessLevel.ReadWrite,
            Role = "Admin",
            MachineFingerprintHash = machineHash,
            MaxHardwareIds = envelope.Payload.MaxHardwareIds,
            MaxAdmins = envelope.Payload.MaxAdmins,
            MaxSubAdmins = envelope.Payload.MaxSubAdmins,
            MaxUsers = envelope.Payload.MaxUsers,
            IssuedAtUtc = envelope.Payload.IssuedAtUtc,
            PlanStartDateUtc = envelope.Payload.PlanStartDateUtc ?? envelope.Payload.IssuedAtUtc,
            ExpiresAtUtc = expiresAt,
            PlanEndDateUtc = expiresAt,
            LastValidatedUtc = now,
            LastTrustedRunUtc = Max(now, lastTrustedRun ?? now),
            StatusReason = "Licencia activa y enlazada a esta maquina."
        };
    }

    private static DateTime? ComputeExpiration(LicensePayload payload)
    {
        if (payload.PlanEndDateUtc.HasValue)
            return payload.PlanEndDateUtc;

        return payload.Type switch
        {
            LicenseType.Lifetime => null,
            LicenseType.Monthly => payload.IssuedAtUtc.AddMonths(1),
            LicenseType.Annual => payload.IssuedAtUtc.AddYears(1),
            _ => payload.ExpiresAtUtc
        };
    }

    private async Task<LicenseInfo> ApplyHardwareLimitAsync(LicenseInfo license)
    {
        if (license.MaxHardwareIds == int.MaxValue)
            return await RegisterHardwareBindingAsync(license);

        try
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LicenseDbContext>();
            var machineHash = license.MachineFingerprintHash;
            var existing = await dbContext.HardwareBindings
                .FirstOrDefaultAsync(binding => binding.MachineFingerprintHash == machineHash)
                .ConfigureAwait(false);

            if (existing is not null)
            {
                existing.LastSeenUtc = DateTime.UtcNow;
                await dbContext.SaveChangesAsync().ConfigureAwait(false);
                return license;
            }

            var registeredHardwareCount = await dbContext.HardwareBindings
                .Select(binding => binding.MachineFingerprintHash)
                .Distinct()
                .CountAsync()
                .ConfigureAwait(false);

            if (registeredHardwareCount >= license.MaxHardwareIds)
            {
                return CreateReadOnly(
                    LicenseStatus.ReadOnly,
                    $"MaxHwidLimit superado. Esta terminal no esta autorizada para escribir o sincronizar en LAN. Limite: {license.MaxHardwareIds}.");
            }

            return await RegisterHardwareBindingAsync(license).ConfigureAwait(false);
        }
        catch (DbUpdateException ex)
        {
            Log.Warning(ex, "No se pudo actualizar el registro local de HWID; se activa modo solo lectura.");
            return CreateReadOnly(LicenseStatus.ReadOnly, "No fue posible validar el registro local de HWID en licenses_db.");
        }
        catch (InvalidOperationException ex)
        {
            Log.Warning(ex, "No se pudo resolver LicenseDbContext para validar MaxHwidLimit; se activa modo solo lectura.");
            return CreateReadOnly(LicenseStatus.ReadOnly, "No fue posible validar MaxHwidLimit local.");
        }
    }

    private async Task<LicenseInfo> RegisterHardwareBindingAsync(LicenseInfo license)
    {
        try
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<LicenseDbContext>();
            var machineHash = license.MachineFingerprintHash;
            var existing = await dbContext.HardwareBindings
                .FirstOrDefaultAsync(binding => binding.MachineFingerprintHash == machineHash)
                .ConfigureAwait(false);

            if (existing is null)
            {
                dbContext.HardwareBindings.Add(new OS.Infrastructure.Data.HardwareBinding
                {
                    MachineFingerprintHash = machineHash,
                    FirstSeenUtc = DateTime.UtcNow,
                    LastSeenUtc = DateTime.UtcNow
                });
            }
            else
            {
                existing.LastSeenUtc = DateTime.UtcNow;
            }

            await dbContext.SaveChangesAsync().ConfigureAwait(false);
            return license;
        }
        catch (DbUpdateException ex)
        {
            Log.Warning(ex, "No se pudo registrar el HWID local; se activa modo solo lectura.");
            return CreateReadOnly(LicenseStatus.ReadOnly, "No fue posible registrar el HWID local en licenses_db.");
        }
        catch (InvalidOperationException ex)
        {
            Log.Warning(ex, "No se pudo resolver LicenseDbContext para registrar HWID; se activa modo solo lectura.");
            return CreateReadOnly(LicenseStatus.ReadOnly, "No fue posible registrar el HWID local.");
        }
    }

    [SuppressMessage("IL", "IL3050")]
    [SuppressMessage("IL", "IL2026")]
    private bool VerifySignature(LicenseKeyEnvelope envelope)
    {
        try
        {
            var canonicalPayload = JsonSerializer.Serialize(envelope.Payload, _jsonOptions);
            var payloadBytes = Encoding.UTF8.GetBytes(canonicalPayload);
            var signature = Convert.FromBase64String(envelope.Signature);

            using var certificate = LoadPublicCertificate();
            using var rsa = certificate.GetRSAPublicKey();
            return rsa?.VerifyData(payloadBytes, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1) == true;
        }
        catch (CryptographicException ex)
        {
            Log.Warning(ex, "No se pudo verificar la firma criptografica de la licencia.");
            return false;
        }
        catch (FormatException ex)
        {
            Log.Warning(ex, "La firma de licencia no tiene formato Base64 valido.");
            return false;
        }
        catch (FileNotFoundException ex)
        {
            Log.Warning(ex, "No se encontro el certificado publico de licencias.");
            return false;
        }
        catch (InvalidOperationException ex)
        {
            Log.Warning(ex, "No fue posible cargar la llave publica de licencia.");
            return false;
        }
    }

    private static X509Certificate2 LoadPublicCertificate()
    {
        var configuredPath = Environment.GetEnvironmentVariable("SOFTWAREOS_LICENSE_CERT_PATH");
        var candidates = new[]
        {
            configuredPath,
            ClinicOsCertificatePaths.GetClientLicensePublicPath(),
            ClinicOsCertificatePaths.GetLicenseSigningPublicPath(),
            Path.Combine(AppContext.BaseDirectory, "certificates", ClinicOsCertificatePaths.LicenseSigningPublicFileName)
        };

        var path = candidates
            .Where(candidate => !string.IsNullOrWhiteSpace(candidate))
            .FirstOrDefault(File.Exists)
            ?? throw new FileNotFoundException(
                $"No se encontro el certificado publico de licencias ({ClinicOsCertificatePaths.LicenseSigningPublicFileName}). " +
                "Ejecute scripts/security/rotation/Invoke-FullCertificateRotation.ps1 en la estacion emisora.");

        var certificate = new X509Certificate2(path);
        var thumbprint = certificate.Thumbprint?.Replace(":", string.Empty, StringComparison.Ordinal);
        if (!string.IsNullOrWhiteSpace(thumbprint)
            && ClinicOsCertificatePaths.RevokedThumbprints.Contains(thumbprint))
        {
            certificate.Dispose();
            throw new CryptographicException(
                "El certificado publico de licencias esta revocado. Instale el certificado V2 emitido tras la rotacion.");
        }

        return certificate;
    }

    private async Task<LicenseKeyEnvelope> ReadEnvelopeAsync(string keyPath)
    {
        await using var stream = File.OpenRead(keyPath);
#pragma warning disable IL2026, IL3050 // LicenseKeyEnvelope is a sealed offline DTO and its JSON shape is fixed by the signed .key contract.
        var envelope = await JsonSerializer.DeserializeAsync<LicenseKeyEnvelope>(stream, _jsonOptions).ConfigureAwait(false);
#pragma warning restore IL2026, IL3050
        return envelope ?? throw new InvalidOperationException("El archivo .key esta vacio o corrupto.");
    }

    private static bool PathsEqual(string left, string right) =>
        string.Equals(
            Path.GetFullPath(left).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            Path.GetFullPath(right).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            StringComparison.OrdinalIgnoreCase);

    private static bool VerifyPin(string pin, string expectedHash, string salt)
    {
        if (pin.Length < 6 || pin.Any(c => c < '0' || c > '9'))
            return false;

        var actual = HashPin(pin, salt);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(actual),
            Encoding.UTF8.GetBytes(expectedHash));
    }

    public static string HashPin(string pin, string salt)
    {
        using var pbkdf2 = new Rfc2898DeriveBytes(
            pin,
            Convert.FromBase64String(salt),
            600000,
            HashAlgorithmName.SHA256);
        return Convert.ToBase64String(pbkdf2.GetBytes(32));
    }

    [SuppressMessage("IL", "IL3050")]
    [SuppressMessage("IL", "IL2026")]
    private DateTime? ReadLastTrustedRunUtc()
    {
        var path = Path.Combine(_licenseDirectory, StateFileName);
        if (!File.Exists(path))
            return null;

        try
        {
            var protectedBytes = File.ReadAllBytes(path);
            var bytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.LocalMachine);
            var state = JsonSerializer.Deserialize<LicenseRuntimeState>(Encoding.UTF8.GetString(bytes), _jsonOptions);
            return state?.LastTrustedRunUtc;
        }
        catch (CryptographicException ex)
        {
            Log.Warning(ex, "El estado local de licencia no pudo descifrarse; se asume manipulacion de reloj.");
            return DateTime.UtcNow.AddYears(100);
        }
        catch (JsonException ex)
        {
            Log.Warning(ex, "El estado local de licencia esta corrupto; se asume manipulacion de reloj.");
            return DateTime.UtcNow.AddYears(100);
        }
        catch (IOException ex)
        {
            Log.Warning(ex, "No se pudo leer el estado local de licencia; se asume manipulacion de reloj.");
            return DateTime.UtcNow.AddYears(100);
        }
    }

    [SuppressMessage("IL", "IL3050")]
    [SuppressMessage("IL", "IL2026")]
    private void PersistTrustedRun(LicenseInfo license)
    {
        var trustedRun = Max(license.LastTrustedRunUtc, DateTime.UtcNow);
        var state = new LicenseRuntimeState
        {
            LicenseId = license.LicenseId,
            MachineFingerprintHash = license.MachineFingerprintHash,
            PlanEndDateUtc = license.PlanEndDateUtc,
            LastTrustedRunUtc = trustedRun
        };
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(state, _jsonOptions));
        var protectedBytes = ProtectedData.Protect(bytes, null, DataProtectionScope.LocalMachine);
        File.WriteAllBytes(Path.Combine(_licenseDirectory, StateFileName), protectedBytes);
    }

    private static LicenseInfo CreateMissingLicense(string reason) => new()
    {
        Status = LicenseStatus.Missing,
        AccessLevel = DataAccessLevel.ReadOnly,
        Role = "User",
        LastValidatedUtc = DateTime.UtcNow,
        StatusReason = reason
    };

    private LicenseInfo CreateReadOnly(LicenseStatus status, string reason) => new()
    {
        Status = status,
        AccessLevel = DataAccessLevel.ReadOnly,
        Role = "User",
        MachineFingerprintHash = GetMachineFingerprintHash(),
        LastValidatedUtc = DateTime.UtcNow,
        LastTrustedRunUtc = ReadLastTrustedRunUtc() ?? DateTime.UtcNow,
        StatusReason = reason
    };

    private static DateTime Max(DateTime left, DateTime right) => left >= right ? left : right;

    #region Pending License & Renewal Logic (FASE 3.1)

    /// <summary>
    /// Importa una licencia pendiente (renovación anticipada).
    /// Se activa automáticamente cuando la licencia actual expira.
    /// </summary>
    public async Task ImportPendingLicenseAsync(string keyFilePath, string pin)
    {
        if (!File.Exists(keyFilePath))
            throw new FileNotFoundException("No se encontro el archivo .key indicado.", keyFilePath);

        var envelope = await ReadEnvelopeAsync(keyFilePath).ConfigureAwait(false);
        var pendingLicense = ValidateEnvelope(envelope, pin);

        if (!pendingLicense.CanWrite && pendingLicense.Status != LicenseStatus.Expired)
            throw new InvalidOperationException($"Licencia pendiente invalida: {pendingLicense.StatusReason}");

        // Validar que la nueva licencia tiene mayor expiración o es renovación válida
        var currentExpires = Current.ExpiresAtUtc ?? DateTime.MaxValue;
        var pendingExpires = pendingLicense.ExpiresAtUtc ?? DateTime.MaxValue;

        if (pendingExpires <= currentExpires && Current.Status != LicenseStatus.Expired)
        {
            throw new InvalidOperationException(
                "La licencia pendiente debe tener fecha de expiración posterior a la licencia actual.");
        }

        // Guardar como licencia pendiente
        var pendingPath = Path.Combine(_licenseDirectory, PendingLicenseFileName);
        if (!PathsEqual(keyFilePath, pendingPath))
            File.Copy(keyFilePath, pendingPath, overwrite: true);
        _pendingLicense = pendingLicense;

        Log.Information("Licencia pendiente importada: {LicenseId}, expira: {ExpiresAt}",
            pendingLicense.LicenseId, pendingExpires);
    }

    /// <summary>
    /// Verifica si hay una licencia pendiente disponible.
    /// </summary>
    public bool HasPendingLicense()
    {
        var pendingPath = Path.Combine(_licenseDirectory, PendingLicenseFileName);
        return File.Exists(pendingPath);
    }

    /// <summary>
    /// Obtiene información de la licencia pendiente sin activarla.
    /// </summary>
    public async Task<LicenseInfo?> GetPendingLicenseInfoAsync(string pin)
    {
        var pendingPath = Path.Combine(_licenseDirectory, PendingLicenseFileName);
        if (!File.Exists(pendingPath))
            return null;

        try
        {
            var envelope = await ReadEnvelopeAsync(pendingPath).ConfigureAwait(false);
            return ValidateEnvelope(envelope, pin);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Activa la licencia pendiente como licencia actual.
    /// </summary>
    private async Task<bool> ActivatePendingLicenseAsync(string pin)
    {
        var pendingPath = Path.Combine(_licenseDirectory, PendingLicenseFileName);
        if (!File.Exists(pendingPath))
            return false;

        try
        {
            var envelope = await ReadEnvelopeAsync(pendingPath).ConfigureAwait(false);
            var pendingLicense = ValidateEnvelope(envelope, pin);

            if (!pendingLicense.CanWrite)
                return false;

            // Reemplazar licencia actual con la pendiente
            var currentPath = Path.Combine(_licenseDirectory, LicenseFileName);
            File.Copy(pendingPath, currentPath, overwrite: true);
            File.Delete(pendingPath);

            Current = pendingLicense;
            _pendingLicense = null;

            // Persistir estado
            PersistTrustedRun(Current);

            Log.Information("Licencia pendiente activada automaticamente: {LicenseId}", Current.LicenseId);
            return true;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error al activar licencia pendiente");
            return false;
        }
    }

    /// <summary>
    /// Verifica si la licencia actual expiró y activa la pendiente si aplica.
    /// </summary>
    public async Task CheckAndActivatePendingLicenseAsync(string pin)
    {
        // Si la licencia actual está expirada o en modo solo lectura, intentar activar pendiente
        if (Current.Status == LicenseStatus.Expired || 
            Current.Status == LicenseStatus.ReadOnly ||
            (Current.ExpiresAtUtc.HasValue && DateTime.UtcNow > Current.ExpiresAtUtc.Value))
        {
            if (HasPendingLicense())
            {
                var activated = await ActivatePendingLicenseAsync(pin).ConfigureAwait(false);
                if (activated)
                {
                    Log.Information("Renovacion automatica completada");
                }
            }
        }
    }

    #endregion

    #region Anti-Tampering (FASE 5)

    /// <summary>
    /// Detecta si el reloj del sistema fue manipulado (retrocedido).
    /// </summary>
    private bool DetectClockTampering()
    {
        var lastTrustedRun = ReadLastTrustedRunUtc();
        if (!lastTrustedRun.HasValue)
            return false;

        var now = DateTime.UtcNow;
        // Si la hora actual es significativamente menor que la última ejecución confiable
        if (now.AddMinutes(ClockSkewGraceMinutes) < lastTrustedRun.Value)
        {
            Log.Warning("Detectada manipulacion de reloj: ahora={Now}, ultima={LastTrusted}",
                now, lastTrustedRun.Value);
            return true;
        }

        return false;
    }

    #endregion

    private static string ToTypeCode(LicenseType type) => type switch
    {
        LicenseType.Lifetime => "00",
        LicenseType.Monthly => "01",
        LicenseType.Annual => "12",
        _ => "--"
    };

    private sealed class LicenseKeyEnvelope
    {
        public string Version { get; set; } = "1";
        public LicensePayload Payload { get; set; } = new();
        public string Signature { get; set; } = string.Empty;
    }

    private sealed class LicensePayload
    {
        public string LicenseId { get; set; } = string.Empty;
        public string Product { get; set; } = "ClinicOS";
        public string TypeCode { get; set; } = "00";
        public LicenseType Type { get; set; }
        public LicenseEdition Edition { get; set; } = LicenseEdition.FullSubAdministrator;
        public MembershipLevel MembershipLevel { get; set; } = MembershipLevel.Level2;
        public LicenseMarket Market { get; set; } = LicenseMarket.Mexico;
        public string MachineFingerprintHash { get; set; } = string.Empty;
        public int MaxHardwareIds { get; set; }
        public int MaxAdmins { get; set; } = 1;
        public int MaxSubAdmins { get; set; }
        public int MaxUsers { get; set; }
        public string PinHash { get; set; } = string.Empty;
        public string PinSalt { get; set; } = string.Empty;
        public DateTime IssuedAtUtc { get; set; }
        public DateTime? PlanStartDateUtc { get; set; }
        public DateTime? ExpiresAtUtc { get; set; }
        public DateTime? PlanEndDateUtc { get; set; }
        public bool Revoked { get; set; }
    }

    private sealed class LicenseRuntimeState
    {
        public string LicenseId { get; set; } = string.Empty;
        public string MachineFingerprintHash { get; set; } = string.Empty;
        public DateTime? PlanEndDateUtc { get; set; }
        public DateTime LastTrustedRunUtc { get; set; }
    }

    private static MembershipLevel ToMembershipLevel(LicenseEdition edition) => edition switch
    {
        LicenseEdition.Demo => MembershipLevel.Level1,
        LicenseEdition.FullStandard => MembershipLevel.Level1,
        LicenseEdition.FullSubAdministrator => MembershipLevel.Level2,
        LicenseEdition.FullAdministrator => MembershipLevel.Level3,
        LicenseEdition.FullUnlimited => MembershipLevel.Level4,
        _ => MembershipLevel.Level1
    };

    private static int MaxHardwareIds(LicenseEdition edition) => edition switch
    {
        LicenseEdition.Demo => 1,
        LicenseEdition.FullStandard => 3,
        LicenseEdition.FullSubAdministrator => 15,
        LicenseEdition.FullAdministrator => 40,
        LicenseEdition.FullUnlimited => int.MaxValue,
        _ => 1
    };
}
