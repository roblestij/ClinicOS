namespace OS.Application.DTOs;

public class ModuleConfigurationDto
{
    public Guid Id { get; set; }
    public string ModuleCode { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? SpecialtyId { get; set; }
    public bool IsActive { get; set; }
    public int AccessLevel { get; set; }
    public string RequiredPermissions { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public string? IconName { get; set; }
    public string? NavigationPath { get; set; }
}
