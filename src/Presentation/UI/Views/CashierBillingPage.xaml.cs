using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using DomainInterfaces = OS.Domain.Interfaces;

namespace OS.Presentation.UI.Views;

public partial class CashierBillingPage : Page
{
    private readonly IOrderAlertService _orderAlertService;
    private readonly DomainInterfaces.IHardwareIdentifier _hardwareIdentifier;
    private readonly IAuditService _auditService;
    private readonly List<ConsultorioBilling> _billingRecords = new();
    private readonly List<ServiceCatalog> _serviceCatalog = new();

    public CashierBillingPage()
    {
        InitializeComponent();
        _orderAlertService = App.ServiceProvider.GetRequiredService<IOrderAlertService>();
        _hardwareIdentifier = App.ServiceProvider.GetRequiredService<DomainInterfaces.IHardwareIdentifier>();
        _auditService = App.ServiceProvider.GetRequiredService<IAuditService>();
    }

    private async void Page_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await LoadCashierBillingAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error cargando caja: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task LoadCashierBillingAsync()
    {
        var hardwareId = await _hardwareIdentifier.GetHardwareIdAsync();
        var hwidHash = hardwareId.CombinedHash;

        HwidHashTextBox.Text = hwidHash;
        _serviceCatalog.Clear();
        _serviceCatalog.AddRange(await _orderAlertService.GetServiceCatalogByHwidAsync(hwidHash));
        ServiceCatalogCombo.ItemsSource = _serviceCatalog;

        await RefreshBillingGridAsync();
    }

    private async Task RefreshBillingGridAsync()
    {
        try
        {
            var hwidHash = HwidHashTextBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(hwidHash))
                return;

            _billingRecords.Clear();
            _billingRecords.AddRange(await _orderAlertService.GetBillingByConsultorioAsync(hwidHash));
            BillingGrid.ItemsSource = _billingRecords.OrderByDescending(x => x.CreatedAt).ToList();

            if (BillingGrid.ItemsSource is not null)
            {
                await _auditService.LogInfoAsync("BILLING", "BILLING_GRID_REFRESHED", $"Billing refreshed for HWID {hwidHash}.", null);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"No se pudo refrescar la vista de caja: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void RefreshBillingButton_Click(object sender, RoutedEventArgs e)
    {
        await RefreshBillingGridAsync();
    }

    private void ServiceCatalogCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ServiceCatalogCombo.SelectedItem is ServiceCatalog catalog)
        {
            ServiceNameTextBox.Text = catalog.Name;
            UnitPriceTextBox.Text = catalog.BasePrice.ToString("F2");
            OrderTypeCombo.Text = catalog.ServiceType;
        }
    }

    private async void CreateBillingButton_Click(object sender, RoutedEventArgs e)
    {
        await SaveBillingAsync();
    }

    private async void SaveBillingButton_Click(object sender, RoutedEventArgs e)
    {
        await SaveBillingAsync();
    }

    private async Task SaveBillingAsync()
    {
        try
        {
            var billing = BuildBillingFromForm();
            billing.CreatedAt = DateTime.UtcNow;

            await _orderAlertService.CreateConsultorioBillingAsync(billing);
            await RefreshBillingGridAsync();

            MessageBox.Show("Registro de caja creado con éxito.", "Caja", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"No se pudo crear el registro de caja: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void MarkAsPaidButton_Click(object sender, RoutedEventArgs e)
    {
        if (BillingGrid.SelectedItem is not ConsultorioBilling billing)
            return;

        try
        {
            billing.BillingStatus = "Paid";
            billing.PaidAt = DateTime.UtcNow;
            await _orderAlertService.UpdateConsultorioBillingAsync(billing);
            await RefreshBillingGridAsync();
            MessageBox.Show("Registro marcado como pagado.", "Caja", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"No se pudo marcar como pagado: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private ConsultorioBilling BuildBillingFromForm()
    {
        if (ServiceCatalogCombo.SelectedItem is not ServiceCatalog selectedService)
            throw new InvalidOperationException("Seleccione un servicio válido de catálogo.");

        if (!Guid.TryParse(PatientIdInputTextBox.Text.Trim(), out var patientId))
            throw new InvalidOperationException("Ingrese un Patient ID válido.");

        if (!Guid.TryParse(DoctorIdInputTextBox.Text.Trim(), out var doctorId))
            throw new InvalidOperationException("Ingrese un Doctor ID válido.");

        if (!decimal.TryParse(QuantityTextBox.Text.Trim(), out var quantity) || quantity <= 0)
            throw new InvalidOperationException("Ingrese una cantidad válida mayor a cero.");

        if (!decimal.TryParse(UnitPriceTextBox.Text.Trim(), out var unitPrice) || unitPrice <= 0)
            throw new InvalidOperationException("Ingrese un precio unitario válido mayor a cero.");

        if (!decimal.TryParse(DiscountTextBox.Text.Trim(), out var discount) || discount < 0)
            throw new InvalidOperationException("Ingrese un descuento válido igual o mayor a cero.");

        return new ConsultorioBilling
        {
            Id = Guid.NewGuid(),
            HwidHash = HwidHashTextBox.Text.Trim(),
            ConsultorioName = ConsultorioNameTextBox.Text.Trim(),
            OrderId = Guid.TryParse(BillingOrderIdTextBox.Text.Trim(), out var orderId) ? orderId : Guid.NewGuid(),
            OrderType = OrderTypeCombo.Text.Trim(),
            ServiceCatalogId = selectedService.Id,
            ServiceCatalog = selectedService,
            Quantity = quantity,
            UnitPrice = unitPrice,
            Discount = discount,
            BillingStatus = "Pending",
            PatientId = patientId,
            DoctorId = doctorId
        };
    }
}
