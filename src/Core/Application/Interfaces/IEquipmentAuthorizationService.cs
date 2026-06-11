namespace OS.Core.Application.Interfaces;

/// <summary>
/// Manages authorization of secondary nodes (Doctor/Staff computers) in LAN deployment.
/// Only authorized HWIDs can connect and operate in the hospital network.
/// </summary>
public interface IEquipmentAuthorizationService
{
    /// <summary>
    /// Authorizes a new equipment (adds to AuthorizedEquipment table).
    /// Throws exception if MaxEquipment limit is reached.
    /// </summary>
    Task<AuthorizedEquipmentDto> AuthorizeEquipmentAsync(
        string machineName,
        string hwid,
        Guid? assignedUserId = null,
        string? adminNote = null);

    /// <summary>
    /// Gets all authorized equipment in the hospital network.
    /// </summary>
    Task<IEnumerable<AuthorizedEquipmentDto>> GetAllAuthorizedEquipmentAsync();

    /// <summary>
    /// Checks if a given HWID is authorized to connect.
    /// </summary>
    Task<bool> IsEquipmentAuthorizedAsync(string hwid);

    /// <summary>
    /// Gets the authorized equipment details by HWID.
    /// </summary>
    Task<AuthorizedEquipmentDto?> GetAuthorizedEquipmentByHwidAsync(string hwid);

    /// <summary>
    /// Deauthorizes an equipment (removes from authorized list).
    /// </summary>
    Task DeauthorizeEquipmentAsync(Guid equipmentId);

    /// <summary>
    /// Updates last connected timestamp for an equipment.
    /// </summary>
    Task UpdateLastConnectedAsync(string hwid);

    /// <summary>
    /// Gets count of authorized equipment vs license maximum.
    /// </summary>
    Task<(int authorized, int maximum)> GetEquipmentCountAsync();
}

/// <summary>
/// DTO for AuthorizedEquipment
/// </summary>
public class AuthorizedEquipmentDto
{
    public Guid Id { get; set; }
    public string MachineName { get; set; } = string.Empty;
    public string HWID { get; set; } = string.Empty;
    public DateTime AuthorizedAtUtc { get; set; }
    public Guid? AssignedUserId { get; set; }
    public bool IsActive { get; set; }
    public string? AdminNote { get; set; }
    public DateTime? LastConnectedUtc { get; set; }
}
