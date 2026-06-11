using OS.Application.DTOs;

namespace OS.Application.Interfaces;

public interface IUserRegistrationService
{
    Task<UserRegistrationResultDto?> RegisterUserAsync(CreateUserRegistrationDto dto);
    Task<List<string>> GetAvailableRolesAsync();
}
