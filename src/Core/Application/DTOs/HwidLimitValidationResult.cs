namespace OS.Application.DTOs;

public class HwidLimitValidationResult
{
    public bool IsValid { get; set; }
    public string? Message { get; set; }
    public LimitProximityLevel ProximityLevel { get; set; }
}
