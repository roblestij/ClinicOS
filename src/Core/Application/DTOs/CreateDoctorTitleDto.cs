namespace OS.Application.DTOs;

public class CreateDoctorTitleDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid SpecialtyId { get; set; }
    public string Abbreviation { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
}
