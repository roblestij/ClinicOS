using System.Runtime.Versioning;
using OS.Application.Interfaces;
using OS.Core.Application.Interfaces;
using OS.Domain.Interfaces;
using OS.Infrastructure.Configuration;
using Serilog;

namespace OS.Infrastructure.Services;

/// <summary>
/// Authenticates secondary nodes (Doctor/Staff computers) joining the hospital LAN.
/// Validates current machine HWID against AuthorizedEquipment table.
/// Blocks startup if HWID is not authorized.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class SecondaryNodeAuthenticationService : ISecondaryNodeAuthenticationService
{
    private readonly IHardwareIdentifier _hardwareIdentifier;
    private readonly IEquipmentAuthorizationService _equipmentService;
    private readonly IDeploymentModeService _deploymentMode;

    public SecondaryNodeAuthenticationService(
        IHardwareIdentifier hardwareIdentifier,
        IEquipmentAuthorizationService equipmentService,
        IDeploymentModeService deploymentMode)
    {
        _hardwareIdentifier = hardwareIdentifier ?? throw new ArgumentNullException(nameof(hardwareIdentifier));
        _equipmentService = equipmentService ?? throw new ArgumentNullException(nameof(equipmentService));
        _deploymentMode = deploymentMode ?? throw new ArgumentNullException(nameof(deploymentMode));
    }

    /// <summary>
    /// Authenticates this machine as a secondary node in LAN deployment.
    /// </summary>
    public async Task<NodeAuthenticationResult> AuthenticateNodeAsync()
    {
        try
        {
            var result = new NodeAuthenticationResult();

            // Get current machine HWID
            var hwid = GetCurrentMachineHwid();
            result.MachineFingerprintHash = hwid;

            // Only check authorization if LAN mode
            if (_deploymentMode.IsLan)
            {
                Log.Information("Authenticating node in LAN mode. HWID: {HWID}", hwid);

                // Check if this HWID is authorized
                var isAuthorized = await _equipmentService.IsEquipmentAuthorizedAsync(hwid);

                if (isAuthorized)
                {
                    // Get equipment details
                    var equipment = await _equipmentService.GetAuthorizedEquipmentByHwidAsync(hwid);
                    result.IsAuthorized = true;
                    result.AuthorizedEquipment = equipment;

                    // Update last connected time
                    await _equipmentService.UpdateLastConnectedAsync(hwid);

                    Log.Information("Node authenticated successfully. Machine: {MachineName}",
                        equipment?.MachineName ?? "Unknown");
                }
                else
                {
                    result.IsAuthorized = false;
                    result.BlockStartup = true;
                    result.DenialReason = $"Equipo no autorizado. HWID: {hwid}. Contacte al administrador del hospital para dar de alta este dispositivo.";

                    Log.Warning("Node authentication FAILED. Unauthorized HWID: {HWID}", hwid);
                }
            }
            else
            {
                // Standalone mode - no authorization needed
                result.IsAuthorized = true;
                Log.Debug("Node in Standalone mode - authorization not required");
            }

            return result;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error during node authentication");
            return new NodeAuthenticationResult
            {
                IsAuthorized = false,
                BlockStartup = true,
                DenialReason = $"Error de autenticación del nodo: {ex.Message}"
            };
        }
    }

    /// <summary>
    /// Gets current machine's hardware fingerprint (HWID).
    /// </summary>
    public string GetCurrentMachineHwid()
    {
        try
        {
            var cpuId = _hardwareIdentifier.GetCpuId();
            var motherboardId = _hardwareIdentifier.GetMotherboardId();
            var hardwareId = new OS.Infrastructure.Security.HardwareId(cpuId, motherboardId);
            return hardwareId.CombinedHash;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error getting current machine HWID");
            // Return a placeholder that will definitely fail authorization
            return "ERROR_GETTING_HWID";
        }
    }

    /// <summary>
    /// Blocks application with unauthorized message.
    /// </summary>
    public void BlockUnauthorizedNode(string hwid)
    {
        Log.Fatal("BLOCKING UNAUTHORIZED NODE. HWID: {HWID}", hwid);

        var msg = $"EQUIPO NO AUTORIZADO\n\n" +
                  $"Este dispositivo (HWID: {hwid}) no está registrado en el sistema de la clínica.\n\n" +
                  $"Contacte al administrador del hospital para autorizar este equipo antes de continuar.";

        // Log the message instead of showing MessageBox
        Log.Fatal(msg);

        // Throwing exception to block startup - UI layer will handle the display
        throw new UnauthorizedAccessException($"Equipment not authorized. HWID: {hwid}");
    }
}
