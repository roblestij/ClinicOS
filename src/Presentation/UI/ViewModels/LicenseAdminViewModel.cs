using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using OS.Application.Interfaces;
using OS.Domain.Entities;

namespace OS.Presentation.UI.ViewModels;

/// <summary>
/// ViewModel para el módulo de administración de licencias.
/// Maneja lista de dispositivos y aprobación/rechazo de solicitudes.
/// </summary>
public partial class LicenseAdminViewModel : ObservableObject
{
    private readonly ILicenseApprovalService _licenseApprovalService;
    private readonly ILogger<LicenseAdminViewModel> _logger;
    private Guid _currentAdminRegistrationId;

    [ObservableProperty]
    private ObservableCollection<LicenseRequest> _pendingRequests = new();

    [ObservableProperty]
    private ObservableCollection<LicenseDistribution> _distributedLicenses = new();

    [ObservableProperty]
    private LicenseRequest? _selectedRequest;

    [ObservableProperty]
    private LicenseDistribution? _selectedDistribution;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private int _activeLicenseCount;

    [ObservableProperty]
    private int _maxLicenseLimit;

    public string LicenseUsageText => $"Licencias activas: {ActiveLicenseCount} / {MaxLicenseLimit}";

    public LicenseAdminViewModel(
        ILicenseApprovalService licenseApprovalService,
        ILogger<LicenseAdminViewModel> logger)
    {
        _licenseApprovalService = licenseApprovalService;
        _logger = logger;

        // El AdminRegistrationId debe obtenerse del contexto del usuario actual
        // Por ahora, se usa Guid.Empty como placeholder
        _currentAdminRegistrationId = Guid.Empty;
    }

    public void SetAdminRegistrationId(Guid adminRegistrationId)
    {
        _currentAdminRegistrationId = adminRegistrationId;
    }

    [RelayCommand]
    private async Task LoadDataAsync()
    {
        try
        {
            StatusMessage = "Cargando datos...";

            var pendingTasks = new List<Task>
            {
                LoadPendingRequestsAsync(),
                LoadDistributedLicensesAsync(),
                LoadLicenseStatsAsync()
            };

            await Task.WhenAll(pendingTasks).ConfigureAwait(false);

            StatusMessage = $"Datos cargados. {PendingRequests.Count} solicitudes pendientes.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar datos de administración de licencias");
            StatusMessage = $"Error: {ex.Message}";
        }
    }

    private async Task LoadPendingRequestsAsync()
    {
        var requests = await _licenseApprovalService.GetPendingRequestsAsync(_currentAdminRegistrationId).ConfigureAwait(false);
        
        PendingRequests.Clear();
        foreach (var request in requests)
        {
            PendingRequests.Add(request);
        }
    }

    private async Task LoadDistributedLicensesAsync()
    {
        var licenses = await _licenseApprovalService.GetDistributedLicensesAsync(_currentAdminRegistrationId).ConfigureAwait(false);
        
        DistributedLicenses.Clear();
        foreach (var license in licenses)
        {
            DistributedLicenses.Add(license);
        }
    }

    private async Task LoadLicenseStatsAsync()
    {
        ActiveLicenseCount = await _licenseApprovalService.GetActiveLicenseCountAsync(_currentAdminRegistrationId).ConfigureAwait(false);
        OnPropertyChanged(nameof(LicenseUsageText));
    }

    [RelayCommand(CanExecute = nameof(CanApproveRequest))]
    private async Task ApproveRequestAsync()
    {
        if (SelectedRequest == null)
            return;

        try
        {
            StatusMessage = "Aprobando solicitud...";

            var distribution = await _licenseApprovalService.ApproveRequestAsync(
                SelectedRequest.Id,
                _currentAdminRegistrationId,
                "Aprobado por administrador").ConfigureAwait(false);

            if (distribution != null)
            {
                StatusMessage = "Solicitud aprobada y licencia generada exitosamente.";
                await LoadDataAsync().ConfigureAwait(false);
            }
            else
            {
                StatusMessage = "Error: No se pudo aprobar la solicitud (límite alcanzado o error interno).";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al aprobar solicitud de licencia");
            StatusMessage = $"Error al aprobar: {ex.Message}";
        }
    }

    private bool CanApproveRequest() => SelectedRequest != null;

    [RelayCommand(CanExecute = nameof(CanDenyRequest))]
    private async Task DenyRequestAsync()
    {
        if (SelectedRequest == null)
            return;

        try
        {
            StatusMessage = "Denegando solicitud...";

            var result = await _licenseApprovalService.DenyRequestAsync(
                SelectedRequest.Id,
                _currentAdminRegistrationId,
                "Denegado por administrador").ConfigureAwait(false);

            if (result)
            {
                StatusMessage = "Solicitud denegada exitosamente.";
                await LoadDataAsync().ConfigureAwait(false);
            }
            else
            {
                StatusMessage = "Error: No se pudo denegar la solicitud.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al denegar solicitud de licencia");
            StatusMessage = $"Error al denegar: {ex.Message}";
        }
    }

    private bool CanDenyRequest() => SelectedRequest != null;

    [RelayCommand(CanExecute = nameof(CanRevokeLicense))]
    private async Task RevokeLicenseAsync()
    {
        if (SelectedDistribution == null)
            return;

        try
        {
            StatusMessage = "Revocando licencia...";

            var result = await _licenseApprovalService.RevokeLicenseAsync(
                SelectedDistribution.Id,
                _currentAdminRegistrationId,
                "Revocado por administrador").ConfigureAwait(false);

            if (result)
            {
                StatusMessage = "Licencia revocada exitosamente.";
                await LoadDataAsync().ConfigureAwait(false);
            }
            else
            {
                StatusMessage = "Error: No se pudo revocar la licencia.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al revocar licencia");
            StatusMessage = $"Error al revocar: {ex.Message}";
        }
    }

    private bool CanRevokeLicense() => SelectedDistribution != null && SelectedDistribution.IsActive;
}
