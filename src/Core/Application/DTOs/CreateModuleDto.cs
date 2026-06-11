namespace OS.Application.DTOs;

public class CreateModuleDto
{
    public string ModuleCode { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? SpecialtyId { get; set; }
    public bool IsActive { get; set; } = true;
    public int AccessLevel { get; set; } = 1;
    public List<string>? RequiredPermissions { get; set; }
    public int DisplayOrder { get; set; }
    public string? IconName { get; set; }
    public string? NavigationPath { get; set; }
}
