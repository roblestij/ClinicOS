using OS.Application.DTOs;
using OS.Application.Interfaces;
using OS.Core.Application.Interfaces;
using OS.Domain.Entities;
using System.Security.Cryptography;
using IRuntimeAccessPolicy = OS.Domain.Interfaces.IRuntimeAccessPolicy;

namespace OS.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditService _auditService;
    private readonly IComplianceManager _complianceManager;
    private readonly IRuntimeAccessPolicy _accessPolicy;
    private readonly IReadOnlyModeService _readOnlyModeService;
    private readonly OS.Domain.Interfaces.ILicenseService _licenseService;
    private readonly IAuthorizedPersonnelService _authorizedPersonnelService;
    private readonly ISecondaryNodeAuthenticationService _secondaryNodeAuthenticationService;
    private DateTime _lastActivity;
    private bool _isAuthenticated;
    private UserDto? _currentUser;

    public AuthService(IUnitOfWork unitOfWork, IAuditService auditService, IComplianceManager complianceManager,
        IRuntimeAccessPolicy accessPolicy, IReadOnlyModeService readOnlyModeService, OS.Domain.Interfaces.ILicenseService licenseService,
        IAuthorizedPersonnelService authorizedPersonnelService, ISecondaryNodeAuthenticationService secondaryNodeAuthenticationService)
    {
        _unitOfWork = unitOfWork;
        _auditService = auditService;
        _complianceManager = complianceManager;
        _accessPolicy = accessPolicy;
        _readOnlyModeService = readOnlyModeService;
        _licenseService = licenseService;
        _authorizedPersonnelService = authorizedPersonnelService;
        _secondaryNodeAuthenticationService = secondaryNodeAuthenticationService;
        _lastActivity = DateTime.UtcNow;
    }

    public async Task<AuthResultDto> LoginAsync(LoginDto dto)
    {
        if (dto is null)
            throw new ArgumentNullException(nameof(dto));

        var secondaryNodeAuthorized = false;
        var authResult = await _secondaryNodeAuthenticationService.AuthenticateNodeAsync().ConfigureAwait(false);
        if (authResult.IsAuthorized)
        {
            secondaryNodeAuthorized = true;
        }
        else if (_readOnlyModeService.RequiresLicense)
        {
            await _auditService.LogAsync("LOGIN_BLOCKED", "Node", null, null, authResult.DenialReason ?? "Node authorization denied.");
            return new AuthResultDto
            {
                Success = false,
                Error = authResult.DenialReason ?? "Equipment node not authorized."
            };
        }

        if (_readOnlyModeService.RequiresLicense && !secondaryNodeAuthorized)
        {
            var license = await _licenseService.ValidateCurrentMachineAsync().ConfigureAwait(false);
            if (!license.CanWrite)
            {
                await _auditService.LogAsync("LOGIN_BLOCKED", "License", null, null, license.StatusReason);
                return new AuthResultDto
                {
                    Success = false,
                    Error = $"Licencia inválida o HWID no autorizado: {license.StatusReason}"
                };
            }
        }

        var adminExists = (await _unitOfWork.Repository<User>()
            .FindAsync(u => u.Role == "ADMIN" && u.IsActive)).Any();

        if (!adminExists)
        {
            await _auditService.LogAsync("LOGIN_BLOCKED", "User", null, null, "Primary administrator is not registered.");
            return new AuthResultDto
            {
                Success = false,
                Error = "El registro del administrador principal es obligatorio antes de iniciar sesión."
            };
        }

        if (!await _authorizedPersonnelService.AnyAsync())
        {
            await _auditService.LogAsync("LOGIN_BLOCKED", "AuthorizedPersonnel", null, null, "No authorized personnel configured.");
            return new AuthResultDto
            {
                Success = false,
                Error = "No se ha completado el registro de personal autorizado."
            };
        }

        var users = await _unitOfWork.Repository<User>()
            .FindAsync(u => u.Username == dto.Username && u.IsActive);
        var user = users.FirstOrDefault();

        if (user == null || !Pbkdf2PasswordHasher.VerifyPassword(dto.Password, user.PasswordHash))
        {
            await _auditService.LogAsync("LOGIN_FAILED", "User", user?.Id.ToString(), null, $"Username: {dto.Username}");
            return new AuthResultDto { Success = false, Error = "Invalid credentials" };
        }

        if (!await _authorizedPersonnelService.ValidateUserAuthorizationAsync(user.Id))
        {
            await _auditService.LogAsync("LOGIN_FAILED", "User", user.Id.ToString(), null, "User not authorized personnel");
            return new AuthResultDto { Success = false, Error = "Access denied: User is not in the authorized personnel list or is inactive." };
        }

        _isAuthenticated = true;
        _currentUser = new UserDto
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            Role = user.Role,
            Permissions = user.Permissions
        };

        if (!_accessPolicy.IsReadOnly)
        {
            user.LastLogin = DateTime.UtcNow;
            await _unitOfWork.Repository<User>().UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync();
        }

        _lastActivity = DateTime.UtcNow;

        await _auditService.LogAsync("LOGIN_SUCCESS", "User", user.Id.ToString(), null, null);

        var expiresAt = DateTime.UtcNow.AddHours(8);
        return new AuthResultDto
        {
            Success = true,
            User = _currentUser,
            ExpiresAt = expiresAt
        };
    }

    public async Task LogoutAsync()
    {
        if (_currentUser != null)
        {
            await _auditService.LogAsync("LOGOUT", "User", _currentUser.Id.ToString(), null, null);
        }

        _isAuthenticated = false;
        _currentUser = null;
    }

    public Task<bool> IsAuthenticatedAsync()
    {
        return Task.FromResult(_isAuthenticated);
    }

    public Task ExtendSessionAsync()
    {
        _lastActivity = DateTime.UtcNow;
        return Task.CompletedTask;
    }

    public Task<bool> CheckSessionTimeoutAsync()
    {
        var timeoutMinutes = _complianceManager.AutoLogoutMinutes;
        var inactiveDuration = DateTime.UtcNow - _lastActivity;
        var isTimedOut = inactiveDuration.TotalMinutes > timeoutMinutes;

        if (isTimedOut && _isAuthenticated)
        {
            _isAuthenticated = false;
        }

        return Task.FromResult(isTimedOut);
    }
}

internal static class Pbkdf2PasswordHasher
{
    private const int Iterations = 600000;
    private const int HashSize = 32;
    private const int SaltSize = 16;

    public static string HashPassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("La contraseÃ±a no puede estar vacÃ­a.", nameof(password));

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256);
        var hash = pbkdf2.GetBytes(HashSize);
        var hashWithSalt = new byte[SaltSize + HashSize];
        Buffer.BlockCopy(salt, 0, hashWithSalt, 0, SaltSize);
        Buffer.BlockCopy(hash, 0, hashWithSalt, SaltSize, HashSize);
        return Convert.ToBase64String(hashWithSalt);
    }

    public static bool VerifyPassword(string password, string storedHash)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(storedHash))
            return false;

        try
        {
            var hashWithSalt = Convert.FromBase64String(storedHash);
            if (hashWithSalt.Length != SaltSize + HashSize)
                return false;

            var salt = new byte[SaltSize];
            Buffer.BlockCopy(hashWithSalt, 0, salt, 0, SaltSize);
            using var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256);
            var computedHash = pbkdf2.GetBytes(HashSize);
            var storedHashBytes = new byte[HashSize];
            Buffer.BlockCopy(hashWithSalt, SaltSize, storedHashBytes, 0, HashSize);
            return CryptographicOperations.FixedTimeEquals(storedHashBytes, computedHash);
        }
        catch (FormatException)
        {
            return false;
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}



