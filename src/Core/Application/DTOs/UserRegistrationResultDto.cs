namespace OS.Application.DTOs;

public class UserRegistrationResultDto
{
    public UserDto User { get; set; } = new();
    public string? Error { get; set; }
    public bool Success { get; set; }
}
