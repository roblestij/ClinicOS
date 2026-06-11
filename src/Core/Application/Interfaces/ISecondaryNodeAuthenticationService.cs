using OS.Domain.Entities;

namespace OS.Core.Application.Interfaces;

/// <summary>
/// Authenticates secondary nodes (Doctor/Staff computers) when joining hospital network.
/// Validates HWID against AuthorizedEquipment table.
/// Only in LAN deployment mode.
/// </summary>
public interface ISecondaryNodeAuthenticationService
{
    /// <summary>
    /// Attempts to authenticate this machine as a secondary node.
    /// Checks if current HWID is in AuthorizedEquipment table.
    /// </summary>
    Task<NodeAuthenticationResult> AuthenticateNodeAsync();

    /// <summary>
    /// Gets current machine's HWID.
    /// </summary>
    string GetCurrentMachineHwid();

    /// <summary>
    /// Blocks the application with authorization required message.
    /// Called when HWID is not authorized.
    /// </summary>
    void BlockUnauthorizedNode(string hwid);
}

/// <summary>
/// Result of secondary node authentication
/// </summary>
public class NodeAuthenticationResult
{
    /// <summary>Is this node authorized to operate</summary>
    public bool IsAuthorized { get; set; }

    /// <summary>Current machine HWID</summary>
    public string MachineFingerprintHash { get; set; } = string.Empty;

    /// <summary>Authorized equipment details (if authorized)</summary>
    public AuthorizedEquipmentDto? AuthorizedEquipment { get; set; }

    /// <summary>Reason for denial (if not authorized)</summary>
    public string? DenialReason { get; set; }

    /// <summary>Should application block startup</summary>
    public bool BlockStartup { get; set; }
}
