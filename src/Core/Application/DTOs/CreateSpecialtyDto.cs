namespace OS.Application.DTOs;

public class CreateSpecialtyDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Code { get; set; } = string.Empty;
}
