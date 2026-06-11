using OS.Application.DTOs;
using Microsoft.EntityFrameworkCore;
using OS.Infrastructure.Data;
using OS.Infrastructure.Security;
using OS.Domain.Entities;

namespace OS.Infrastructure.Services;

public class UserRegistrationService : OS.Application.Interfaces.IUserRegistrationService
{
    private readonly ClinicDbContext _dbContext;
    private readonly IPasswordHashingService _passwordHashingService;

    public UserRegistrationService(ClinicDbContext dbContext, IPasswordHashingService passwordHashingService)
    {
        _dbContext = dbContext;
        _passwordHashingService = passwordHashingService;
    }

    public async System.Threading.Tasks.Task<UserRegistrationResultDto?> RegisterUserAsync(CreateUserRegistrationDto dto)
    {
        if (dto is null)
            return new UserRegistrationResultDto { Success = false, Error = "Solicitud de registro invalida." };

        if (string.IsNullOrWhiteSpace(dto.Username) ||
            string.IsNullOrWhiteSpace(dto.Email) ||
            string.IsNullOrWhiteSpace(dto.Password) ||
            string.IsNullOrWhiteSpace(dto.Role))
        {
            return new UserRegistrationResultDto { Success = false, Error = "Campos obligatorios incompletos." };
        }

        if (!string.Equals(dto.Password, dto.ConfirmPassword, StringComparison.Ordinal))
            return new UserRegistrationResultDto { Success = false, Error = "Las contraseñas no coinciden." };

        var username = dto.Username.Trim();
        var email = dto.Email.Trim().ToLowerInvariant();
        var role = dto.Role.Trim().ToUpperInvariant();

        var usernameExists = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(user => user.Username == username)
            .ConfigureAwait(false);
        if (usernameExists)
            return new UserRegistrationResultDto { Success = false, Error = "El nombre de usuario ya existe." };

        var emailExists = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(user => user.Email == email)
            .ConfigureAwait(false);
        if (emailExists)
            return new UserRegistrationResultDto { Success = false, Error = "El correo ya está registrado." };

        var passwordStrength = _passwordHashingService.ValidatePasswordStrength(dto.Password);
        if (!passwordStrength.IsValid)
            return new UserRegistrationResultDto { Success = false, Error = passwordStrength.Message };

        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = username,
            Email = email,
            FullName = string.IsNullOrWhiteSpace(dto.FullName)
                ? $"{dto.FirstName} {dto.LastName}".Trim()
                : dto.FullName.Trim(),
            PasswordHash = _passwordHashingService.HashPassword(dto.Password),
            Role = role,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            Permissions = []
        };

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync().ConfigureAwait(false);

        return new UserRegistrationResultDto
        {
            Success = true,
            User = new UserDto
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                Role = user.Role,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt
            }
        };
    }

    public async System.Threading.Tasks.Task<System.Collections.Generic.List<string>> GetAvailableRolesAsync()
    {
        var roleCodes = await _dbContext.Roles
            .AsNoTracking()
            .OrderBy(role => role.Code)
            .Select(role => role.Code)
            .Distinct()
            .ToListAsync()
            .ConfigureAwait(false);

        return roleCodes.Count > 0
            ? roleCodes
            : new System.Collections.Generic.List<string> { "ADMIN", "DOCTOR", "STAFF" };
    }
}
