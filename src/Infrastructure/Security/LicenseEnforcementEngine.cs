using System.Security;
using System.Text.Json;
using System.Text.Json.Serialization;
using Serilog;

namespace OS.Infrastructure.Security;

/// <summary>
/// Motor de validación y aplicación de licencias con firma digital RSA-4096 y SHA256.
/// </summary>
public sealed class LicenseEnforcementEngine
{
    private readonly LicenseSecurityProvider _securityProvider;
    private readonly ILogger _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    private LicenseStateSnapshot? _currentState;
    private readonly object _stateLock = new object();

    public LicenseEnforcementEngine(LicenseSecurityProvider securityProvider, ILogger logger)
    {
        _securityProvider = securityProvider;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };
    }

    /// <summary>
    /// Valida un archivo de licencia (.key o .renew) y aplica sus reglas.
    /// </summary>
    public LicenseStateSnapshot ValidateLicense(string filePath)
    {
        _logger.Information("Iniciando validación de licencia desde: {FilePath}", filePath);

        try
        {
            // Paso A: Leer contenido del archivo
            var fileContent = File.ReadAllText(filePath);
            var container = ParseLicenseFile(fileContent);

            // Paso B: Verificar firma con RSA-4096 + SHA256
            if (!VerifyLicenseSignature(container))
            {
                _logger.Error("Validación de firma fallida para: {FilePath}", filePath);
                throw new SecurityException($"La firma digital del archivo {filePath} no es válida. El sistema se bloqueará.");
            }

            _logger.Information("Firma digital verificada exitosamente");

            // Paso C: Deserializar payload JSON
            var payload = container.Payload;

            // Validar y aplicar según tipo de archivo
            if (container.FileType == "key")
            {
                return ApplyMasterLicense(payload);
            }
            else if (container.FileType == "renew")
            {
                return ApplyRenewalLicense(payload);
            }
            else
            {
                throw new SecurityException($"Tipo de archivo de licencia no reconocido: {container.FileType}");
            }
        }
        catch (SecurityException)
        {
            _logger.Fatal("Error de seguridad en validación de licencia. Sistema entrará en LOCKDOWN.");
            throw;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error inesperado en validación de licencia");
            throw;
        }
    }

    /// <summary>
    /// Aplica una licencia maestra (.key) configurando todos los parámetros.
    /// </summary>
    private LicenseStateSnapshot ApplyMasterLicense(LicenseFilePayload payload)
    {
        _logger.Information("Aplicando licencia maestra (.key) con ID: {LicenseId}", payload.LicenseId);

        ValidateMasterLicensePayload(payload);

        lock (_stateLock)
        {
            _currentState = new LicenseStateSnapshot
            {
                LicenseId = payload.LicenseId,
                HwidAdmin = payload.HwidAdmin,
                DeploymentMode = payload.DeploymentMode,
                MaxEquipment = payload.MaxEquipment,
                ExpiryDate = payload.ExpiryDate,
                GraceDate = payload.GraceDate,
                Features = new Dictionary<string, bool>(payload.Features),
                LastValidated = DateTime.UtcNow,
                IsLocked = false
            };

            _logger.Information("Licencia maestra aplicada. Modo: {Mode}, Equipos: {Max}, Vencimiento: {Expiry}",
                _currentState.DeploymentMode, _currentState.MaxEquipment, _currentState.ExpiryDate);

            return _currentState;
        }
    }

    /// <summary>
    /// Aplica una renovación (.renew) actualizando solo fechas de vencimiento.
    /// Prohibido modificar MaxEquipment o DeploymentMode.
    /// </summary>
    private LicenseStateSnapshot ApplyRenewalLicense(LicenseFilePayload payload)
    {
        _logger.Information("Aplicando licencia de renovación (.renew) con ID: {LicenseId}", payload.LicenseId);

        if (_currentState == null)
        {
            throw new SecurityException("No hay licencia maestra cargada. Debe cargar una licencia .key primero.");
        }

        // Validar que el LicenseID coincida
        if (_currentState.LicenseId != payload.LicenseId)
        {
            _logger.Error("LicenseID mismatch. Esperado: {Expected}, Recibido: {Received}",
                _currentState.LicenseId, payload.LicenseId);
            throw new SecurityException("El ID de licencia del archivo de renovación no coincide con la licencia actual.");
        }

        // Intentar cambiar DeploymentMode o MaxEquipment debe lanzar excepción
        if (_currentState.DeploymentMode != payload.DeploymentMode)
        {
            _logger.Error("Intento de cambiar DeploymentMode mediante renovación. PROHIBIDO");
            throw new SecurityException("No se puede modificar DeploymentMode mediante un archivo de renovación.");
        }

        if (_currentState.MaxEquipment != payload.MaxEquipment)
        {
            _logger.Error("Intento de cambiar MaxEquipment mediante renovación. PROHIBIDO");
            throw new SecurityException("No se puede modificar MaxEquipment mediante un archivo de renovación.");
        }

        lock (_stateLock)
        {
            // Solo actualizar fechas de vencimiento
            _currentState.ExpiryDate = payload.ExpiryDate;
            _currentState.GraceDate = payload.GraceDate;
            _currentState.LastValidated = DateTime.UtcNow;

            // Actualizar features si es necesario (expansión permitida)
            foreach (var feature in payload.Features)
            {
                _currentState.Features[feature.Key] = feature.Value;
            }

            _logger.Information("Licencia renovada. Nuevo vencimiento: {Expiry}, Gracia: {Grace}",
                _currentState.ExpiryDate, _currentState.GraceDate);

            return _currentState;
        }
    }

    /// <summary>
    /// Verifica la integridad y validez de un estado guardado contra su firma.
    /// </summary>
    public bool VerifyStateIntegrity(LicenseStateSnapshot state)
    {
        if (string.IsNullOrEmpty(state.StateSignatureHex))
        {
            _logger.Warning("Estado sin firma detectado");
            return false;
        }

        try
        {
            // Reconstruir JSON sin la firma para verificación
            var stateForVerification = new LicenseStateSnapshot
            {
                LicenseId = state.LicenseId,
                HwidAdmin = state.HwidAdmin,
                DeploymentMode = state.DeploymentMode,
                MaxEquipment = state.MaxEquipment,
                ExpiryDate = state.ExpiryDate,
                GraceDate = state.GraceDate,
                Features = state.Features,
                LastValidated = state.LastValidated,
                IsLocked = state.IsLocked,
                StateSignatureHex = string.Empty // Sin firma para verificación
            };

            var json = JsonSerializer.Serialize(stateForVerification, _jsonOptions);
            return _securityProvider.VerifySignatureFromHex(json, state.StateSignatureHex);
        }
        catch (Exception ex)
        {
            _logger.Warning(ex, "Error al verificar integridad del estado");
            return false;
        }
    }

    /// <summary>
    /// Obtiene el estado actual de la licencia.
    /// </summary>
    public LicenseStateSnapshot? GetCurrentState()
    {
        lock (_stateLock)
        {
            return _currentState;
        }
    }

    /// <summary>
    /// Verifica si el sistema debe entrar en LOCKDOWN (vencimiento total).
    /// </summary>
    public bool ShouldEnterLockdown()
    {
        lock (_stateLock)
        {
            if (_currentState == null)
                return true; // Sin licencia válida = LOCKDOWN

            var now = DateTime.UtcNow;
            if (now > _currentState.ExpiryDate && now > _currentState.GraceDate)
            {
                _logger.Warning("Sistema en LOCKDOWN: Fechas de vencimiento y gracia superadas");
                _currentState.IsLocked = true;
                return true;
            }

            return false;
        }
    }

    // ==================== Métodos privados ====================

    private bool VerifyLicenseSignature(LicenseFileContainer container)
    {
        if (string.IsNullOrEmpty(container.PayloadJson) || string.IsNullOrEmpty(container.SignatureHex))
        {
            _logger.Error("Archivo de licencia incompleto: falta payload o firma");
            return false;
        }

        return _securityProvider.VerifySignatureFromHex(container.PayloadJson, container.SignatureHex);
    }

    private LicenseFileContainer ParseLicenseFile(string fileContent)
    {
        try
        {
            // Intentar parsear como JSON con firma
            using (var doc = JsonDocument.Parse(fileContent))
            {
                var root = doc.RootElement;

                var container = new LicenseFileContainer
                {
                    FileType = root.TryGetProperty("fileType", out var ft)
                        ? ft.GetString() ?? "key"
                        : "key"
                };

                if (root.TryGetProperty("payload", out var payloadElem) && payloadElem.ValueKind == JsonValueKind.Object)
                {
                    var payloadJson = payloadElem.GetRawText();
                    container.PayloadJson = payloadJson;
                    container.Payload = JsonSerializer.Deserialize<LicenseFilePayload>(payloadJson, _jsonOptions)
                        ?? new LicenseFilePayload();
                }

                if (root.TryGetProperty("signature", out var sigElem))
                {
                    container.SignatureHex = sigElem.GetString() ?? string.Empty;
                }

                return container;
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Error al parsear archivo de licencia");
            throw new SecurityException("Formato de archivo de licencia inválido", ex);
        }
    }

    private void ValidateMasterLicensePayload(LicenseFilePayload payload)
    {
        if (string.IsNullOrEmpty(payload.LicenseId))
            throw new SecurityException("LicenseId no puede estar vacío");

        if (string.IsNullOrEmpty(payload.HwidAdmin))
            throw new SecurityException("HwidAdmin no puede estar vacío");

        if (payload.MaxEquipment <= 0)
            throw new SecurityException("MaxEquipment debe ser mayor a 0");

        if (payload.ExpiryDate <= DateTime.UtcNow)
            throw new SecurityException("ExpiryDate debe ser en el futuro");

        if (payload.GraceDate < payload.ExpiryDate)
            throw new SecurityException("GraceDate no puede ser menor a ExpiryDate");
    }
}
