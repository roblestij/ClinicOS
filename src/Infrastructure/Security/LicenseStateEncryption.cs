using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Serilog;

namespace OS.Infrastructure.Security;

/// <summary>
/// Servicio para cifrar/descifrar el estado de licencia en almacenamiento persistente.
/// Utiliza AES-256-GCM para confidencialidad e integridad.
/// </summary>
public sealed class LicenseStateEncryption
{
    private readonly LicenseSecurityProvider _securityProvider;
    private readonly ILogger _logger;
    private readonly string _stateFilePath;
    private readonly JsonSerializerOptions _jsonOptions;
    private byte[]? _encryptionKey;

    public LicenseStateEncryption(LicenseSecurityProvider securityProvider, ILogger logger)
    {
        _securityProvider = securityProvider;
        _logger = logger;
        _stateFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "SoftwareOS", "ClinicOS", "Security", "license.state.aes"
        );

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        InitializeEncryption();
    }

    /// <summary>
    /// Inicializa la clave de cifrado derivada del hardware.
    /// </summary>
    private void InitializeEncryption()
    {
        try
        {
            // Generar clave de 32 bytes (256 bits) desde máquina + salt
            var machineId = GetMachineIdentifier();
            using (var kdf = new Rfc2898DeriveBytes(machineId, GetSalt(), 100000, HashAlgorithmName.SHA256))
            {
                _encryptionKey = kdf.GetBytes(32);
            }

            _logger.Information("Clave de cifrado de estado inicializada");
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error al inicializar clave de cifrado");
            throw;
        }
    }

    /// <summary>
    /// Guarda el estado de licencia de forma cifrada.
    /// </summary>
    public void SaveStateEncrypted(LicenseStateSnapshot state)
    {
        const int AES_GCM_TAG_SIZE = 16; // 128 bits para GCM
        
        try
        {
            // Crear directorio si no existe
            var directory = Path.GetDirectoryName(_stateFilePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Serializar estado
            var json = JsonSerializer.Serialize(state, _jsonOptions);
            var plaintext = System.Text.Encoding.UTF8.GetBytes(json);

            // Generar nonce (12 bytes para GCM)
            using (var rng = RandomNumberGenerator.Create())
            {
                var nonce = new byte[12];
                rng.GetBytes(nonce);

                // Cifrar con AES-256-GCM
                using (var aes = new AesGcm(_encryptionKey!, AES_GCM_TAG_SIZE))
                {
                    var ciphertext = new byte[plaintext.Length];
                    var tag = new byte[AES_GCM_TAG_SIZE];

                    aes.Encrypt(nonce, plaintext, Array.Empty<byte>(), ciphertext, tag);

                    // Guardar nonce + ciphertext + tag
                    using (var fs = new FileStream(_stateFilePath, FileMode.Create, FileAccess.Write))
                    {
                        fs.Write(nonce, 0, nonce.Length);
                        fs.Write(ciphertext, 0, ciphertext.Length);
                        fs.Write(tag, 0, tag.Length);
                    }

                    _logger.Information("Estado de licencia guardado de forma cifrada en: {Path}", _stateFilePath);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error al guardar estado cifrado");
            throw;
        }
    }

    /// <summary>
    /// Carga y descifra el estado de licencia.
    /// </summary>
    public LicenseStateSnapshot? LoadStateEncrypted()
    {
        const int AES_GCM_TAG_SIZE = 16; // 128 bits para GCM
        
        try
        {
            if (!File.Exists(_stateFilePath))
            {
                _logger.Information("Archivo de estado no encontrado: {Path}", _stateFilePath);
                return null;
            }

            var fileBytes = File.ReadAllBytes(_stateFilePath);

            // Mínimo: 12 (nonce) + 1 (datos) + 16 (tag) = 29 bytes
            if (fileBytes.Length < 29)
            {
                _logger.Warning("Archivo de estado corrupto (tamaño insuficiente)");
                return null;
            }

            // Extraer componentes
            var nonce = new byte[12];
            Array.Copy(fileBytes, 0, nonce, 0, 12);

            var ciphertext = new byte[fileBytes.Length - 12 - AES_GCM_TAG_SIZE];
            Array.Copy(fileBytes, 12, ciphertext, 0, ciphertext.Length);

            var tag = new byte[AES_GCM_TAG_SIZE];
            Array.Copy(fileBytes, fileBytes.Length - AES_GCM_TAG_SIZE, tag, 0, AES_GCM_TAG_SIZE);

            // Descifrar con AES-256-GCM
            using (var aes = new AesGcm(_encryptionKey!, AES_GCM_TAG_SIZE))
            {
                var plaintext = new byte[ciphertext.Length];
                aes.Decrypt(nonce, ciphertext, tag, plaintext);

                var json = System.Text.Encoding.UTF8.GetString(plaintext);
                var state = JsonSerializer.Deserialize<LicenseStateSnapshot>(json, _jsonOptions);

                _logger.Information("Estado de licencia descifrado exitosamente");
                return state;
            }
        }
        catch (CryptographicException ex)
        {
            _logger.Error(ex, "Error al descifrar estado: verificación de integridad fallida");
            return null;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error al cargar estado cifrado");
            return null;
        }
    }

    /// <summary>
    /// Elimina el archivo de estado cifrado.
    /// </summary>
    public void DeleteStateFile()
    {
        try
        {
            if (File.Exists(_stateFilePath))
            {
                File.Delete(_stateFilePath);
                _logger.Information("Archivo de estado eliminado");
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error al eliminar archivo de estado");
            throw;
        }
    }

    /// <summary>
    /// Obtiene información sobre el archivo de estado sin descifrarlo.
    /// </summary>
    public StateFileInfo GetStateFileInfo()
    {
        try
        {
            if (!File.Exists(_stateFilePath))
            {
                return new StateFileInfo { Exists = false };
            }

            var fileInfo = new FileInfo(_stateFilePath);
            return new StateFileInfo
            {
                Exists = true,
                FilePath = _stateFilePath,
                FileSizeBytes = fileInfo.Length,
                LastModified = fileInfo.LastWriteTimeUtc,
                IsValid = fileInfo.Length >= 29 // Mínimo tamaño válido
            };
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error al obtener información del archivo de estado");
            return new StateFileInfo { Exists = false };
        }
    }

    // ==================== Métodos privados ====================

    private string GetMachineIdentifier()
    {
        // Usar identificadores del sistema: ComputerName + MAC
        try
        {
            var computerName = Environment.MachineName;
            var macs = System.Net.NetworkInformation.NetworkInterface
                .GetAllNetworkInterfaces()
                .Where(ni => ni.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up)
                .Select(ni => ni.GetPhysicalAddress().ToString())
                .FirstOrDefault() ?? "unknown";

            return $"{computerName}:{macs}";
        }
        catch
        {
            return Environment.MachineName;
        }
    }

    private byte[] GetSalt()
    {
        // Salt fija pero derivada del nombre de aplicación
        var salt = System.Text.Encoding.UTF8.GetBytes("ClinicOS_LicenseState_2026");
        var hash = System.Security.Cryptography.SHA256.HashData(salt);
        return hash.Take(16).ToArray();
    }
}

/// <summary>
/// Información sobre el archivo de estado.
/// </summary>
public sealed class StateFileInfo
{
    public bool Exists { get; set; }
    public string? FilePath { get; set; }
    public long FileSizeBytes { get; set; }
    public DateTime LastModified { get; set; }
    public bool IsValid { get; set; }
}
