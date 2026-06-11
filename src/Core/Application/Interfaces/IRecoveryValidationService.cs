namespace OS.Application.Interfaces;

public interface IRecoveryValidationService
{
    Task<RecoveryValidationResult> ValidateSystemIntegrityAsync();
}

public class RecoveryValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public Dictionary<string, object> Details { get; set; } = new();
}
