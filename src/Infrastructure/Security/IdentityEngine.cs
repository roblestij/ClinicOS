using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Domain.Interfaces;
using OS.Infrastructure.Data;
using ApplicationAuditService = OS.Application.Interfaces.IAuditService;

namespace OS.Infrastructure.Security;

/// <summary>
/// Motor de identidad centralizado: Usuario + Contraseña + SessionToken + HWID.
/// Validaciones previas a cualquier operación clínica.
/// </summary>
public interface IIdentityEngine
{
    /// <summary>
    /// Autentica usuario contra contraseña y HWID.
    /// Retorna sesión únicamente si credenciales y HWID coinciden.
    /// </summary>
    Task<(bool Success, UserSession? Session, string? ErrorReason)> AuthenticateAsync(
        string username,
        string password,
        string hwidHash,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Valida que la sesión sea vigente y el HWID corresponda.
    /// </summary>
    Task<(bool IsValid, UserSession? Session)> ValidateSessionAsync(
        string sessionToken,
        string currentHwidHash,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene roles del usuario desde caché (refrescado cada 5 min).
    /// </summary>
    Task<List<string>> GetUserRolesAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Invalida sesión y registra logout en auditoría.
    /// </summary>
    Task<bool> InvalidateSessionAsync(string sessionToken, CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifica firma RSA del documento (para firmas digitales de recetas/diagnósticos).
    /// </summary>
    Task<bool> VerifyDocumentSignatureAsync(
        Guid userId,
        string documentContent,
        string signature,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Implementación del IdentityEngine.
/// </summary>
public sealed class IdentityEngine : IIdentityEngine
{
    private readonly ISessionManagementService _sessionService;
    private readonly IPasswordHashingService _hashingService;
    private readonly IHardwareIdentifier _hardwareIdentifier;
    private readonly ApplicationAuditService _auditService;
    private readonly IApplicationDbContext _dbContext;
    private readonly IMemoryCache _cache;
    private const string RoleCacheKeyPrefix = "identity_roles_";
    private const int RoleCacheDurationMinutes = 5;

    public IdentityEngine(
        ISessionManagementService sessionService,
        IPasswordHashingService hashingService,
        IHardwareIdentifier hardwareIdentifier,
        ApplicationAuditService auditService,
        IApplicationDbContext dbContext,
        IMemoryCache cache)
    {
        _sessionService = sessionService ?? throw new ArgumentNullException(nameof(sessionService));
        _hashingService = hashingService ?? throw new ArgumentNullException(nameof(hashingService));
        _hardwareIdentifier = hardwareIdentifier ?? throw new ArgumentNullException(nameof(hardwareIdentifier));
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
    }

    public async Task<(bool Success, UserSession? Session, string? ErrorReason)> AuthenticateAsync(
        string username,
        string password,
        string hwidHash,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return (false, null, "Credenciales inválidas");

        if (string.IsNullOrWhiteSpace(hwidHash))
            return (false, null, "HWID requerido");

        try
        {
            // Buscar usuario por nombre
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Username == username, cancellationToken)
                .ConfigureAwait(false);

            if (user == null)
            {
                await _auditService.LogWarningAsync(
                    "IDENTITY",
                    "LOGIN_FAILED_USER_NOT_FOUND",
                    $"Intento de login para usuario inexistente: {username}").ConfigureAwait(false);

                return (false, null, "Usuario o contraseña incorrectos");
            }

            // Validar contraseña
            if (!_hashingService.VerifyPassword(password, user.PasswordHash))
            {
                await _auditService.LogWarningAsync(
                    "IDENTITY",
                    "LOGIN_FAILED_INVALID_PASSWORD",
                    $"Contraseña inválida para usuario: {username}").ConfigureAwait(false);

                return (false, null, "Usuario o contraseña incorrectos");
            }

            // Crear sesión vinculada a HWID (MachineFingerprintHash)
            var session = await _sessionService.CreateSessionAsync(
                user.Id,
                hwidHash).ConfigureAwait(false);

            await _auditService.LogInfoAsync(
                "IDENTITY",
                "LOGIN_SUCCESS",
                $"Usuario {username} autenticado exitosamente desde HWID {hwidHash.Substring(0, 8)}...").ConfigureAwait(false);

            // Refrescar roles en caché
            await RefreshRoleCacheAsync(user.Id, cancellationToken).ConfigureAwait(false);

            return (true, session, null);
        }
        catch (Exception ex)
        {
            await _auditService.LogCriticalAsync(
                "IDENTITY",
                "LOGIN_CRITICAL_ERROR",
                $"Error crítico en autenticación: {ex.Message}").ConfigureAwait(false);

            return (false, null, "Error en el sistema de autenticación");
        }
    }

    public async Task<(bool IsValid, UserSession? Session)> ValidateSessionAsync(
        string sessionToken,
        string currentHwidHash,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionToken) || string.IsNullOrWhiteSpace(currentHwidHash))
            return (false, null);

        try
        {
            // Validar sesión
            var session = await _sessionService.ValidateSessionByTokenAsync(sessionToken).ConfigureAwait(false);
            if (session == null || !session.IsActive)
            {
                await _auditService.LogWarningAsync(
                    "IDENTITY",
                    "SESSION_INVALID_OR_EXPIRED",
                    $"Sesión inválida o expirada: token truncado {sessionToken.Substring(0, 8)}...").ConfigureAwait(false);

                return (false, null);
            }

            // Validar que HWID no haya cambiado
            if (session.MachineFingerprintHash != currentHwidHash)
            {
                await _auditService.LogCriticalAsync(
                    "IDENTITY",
                    "SESSION_HWID_MISMATCH",
                    $"Intento de reutilizar sesión desde HWID diferente. Sesión: {session.MachineFingerprintHash}, Actual: {currentHwidHash}").ConfigureAwait(false);

                return (false, null);
            }

            return (true, session);
        }
        catch (Exception ex)
        {
            await _auditService.LogErrorAsync(
                "IDENTITY",
                "SESSION_VALIDATION_ERROR",
                $"Error al validar sesión: {ex.Message}").ConfigureAwait(false);

            return (false, null);
        }
    }

    public async Task<List<string>> GetUserRolesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"{RoleCacheKeyPrefix}{userId}";

        if (_cache.TryGetValue(cacheKey, out List<string>? cachedRoles))
            return cachedRoles ?? new List<string>();

        try
        {
            var roles = await _dbContext.UserRoles
                .Where(ur => ur.UserId == userId)
                .Join(_dbContext.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            _cache.Set(
                cacheKey,
                roles,
                new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(RoleCacheDurationMinutes) });

            return roles;
        }
        catch (Exception ex)
        {
            await _auditService.LogErrorAsync(
                "IDENTITY",
                "ROLE_RETRIEVAL_ERROR",
                $"Error al recuperar roles para usuario {userId}: {ex.Message}").ConfigureAwait(false);

            return new List<string>();
        }
    }

    public async Task<bool> InvalidateSessionAsync(string sessionToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sessionToken))
            return false;

        try
        {
            // Buscar sesión para obtener su ID
            var session = await _sessionService.ValidateSessionByTokenAsync(sessionToken).ConfigureAwait(false);
            if (session == null)
                return false;

            await _sessionService.InvalidateSessionAsync(session.Id, SessionLogoutReason.Manual).ConfigureAwait(false);

            await _auditService.LogInfoAsync(
                "IDENTITY",
                "SESSION_INVALIDATED",
                $"Sesión terminada: {sessionToken.Substring(0, 8)}...").ConfigureAwait(false);

            return true;
        }
        catch (Exception ex)
        {
            await _auditService.LogErrorAsync(
                "IDENTITY",
                "SESSION_INVALIDATION_ERROR",
                $"Error al invalidar sesión: {ex.Message}").ConfigureAwait(false);

            return false;
        }
    }

    public async Task<bool> VerifyDocumentSignatureAsync(
        Guid userId,
        string documentContent,
        string signature,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(documentContent) || string.IsNullOrWhiteSpace(signature))
            return false;

        try
        {
            // Nota: Para verificación de firmas digitales, se requeriría almacenar
            // la clave pública RSA por usuario. Por ahora, retorna un placeholder.
            // En producción, implementar con almacenamiento de claves públicas.

            await _auditService.LogInfoAsync(
                "IDENTITY",
                "SIGNATURE_VERIFICATION_ATTEMPTED",
                $"Intento de verificación de firma para usuario {userId}").ConfigureAwait(false);

            return false;
        }
        catch (Exception ex)
        {
            await _auditService.LogErrorAsync(
                "IDENTITY",
                "SIGNATURE_VERIFICATION_ERROR",
                $"Error en verificación de firma: {ex.Message}").ConfigureAwait(false);

            return false;
        }
    }

    private async Task RefreshRoleCacheAsync(Guid userId, CancellationToken cancellationToken)
    {
        var cacheKey = $"{RoleCacheKeyPrefix}{userId}";
        _cache.Remove(cacheKey);
        await GetUserRolesAsync(userId, cancellationToken).ConfigureAwait(false);
    }
}

