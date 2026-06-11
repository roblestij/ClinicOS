using System.Linq;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Domain.Entities;

namespace OS.Presentation.UI.Views;

/// <summary>
/// Página para gestión de órdenes de laboratorio.
/// Permite crear, visualizar, modificar y rastrear órdenes de laboratorio.
/// Integra con HL7 ORM/ORU para interoperabilidad.
/// </summary>
public partial class LabOrdersPage : Page
{
    private readonly ILabOrderService _labOrderService;
    private readonly IAuditService _auditService;
    private IReadOnlyList<LabOrder> _allLabOrders = Array.Empty<LabOrder>();

    public LabOrdersPage()
    {
        InitializeComponent();
        _labOrderService = App.ServiceProvider.GetRequiredService<ILabOrderService>();
        _auditService = App.ServiceProvider.GetRequiredService<IAuditService>();
    }

    private async void Page_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        try
        {
            await LoadLabOrdersAsync();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"Error al cargar órdenes de laboratorio: {ex.Message}",
                "Error",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
    }

    private async Task LoadLabOrdersAsync()
    {
        try
        {
            _allLabOrders = await _labOrderService.GetRecentOrdersAsync();
            LabOrdersGrid.ItemsSource = _allLabOrders;
            UpdateSummaryLabels();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(ex.Message, "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    private async void NewOrderButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (LabOrdersGrid.SelectedItem is not LabOrder selectedOrder)
        {
            System.Windows.MessageBox.Show("Seleccione una orden existente para generar una orden de seguimiento genética.", "Laboratorio", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        try
        {
            var followUpOrder = new LabOrder
            {
                PatientId = selectedOrder.PatientId,
                RequestingPhysicianId = selectedOrder.RequestingPhysicianId,
                RequestDate = DateTime.UtcNow,
                Status = "PENDING",
                Priority = "ROUTINE",
                ClinicalDiagnosis = selectedOrder.ClinicalDiagnosis,
                Notes = "Orden de seguimiento generada desde la consola de laboratorio."
            };

            await _labOrderService.CreateOrderAsync(followUpOrder, Array.Empty<Guid>(), OS.Application.Current.UserId);
            await _auditService.LogInfoAsync("LAB_ORDER", "FOLLOW_UP_CREATED", $"Follow-up order created for patient {selectedOrder.PatientId} from order {selectedOrder.Id}.", OS.Application.Current.UserId);
            await LoadLabOrdersAsync();
            System.Windows.MessageBox.Show($"Orden de seguimiento creada: {followUpOrder.Id}", "Laboratorio", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Error creando orden de laboratorio: {ex.Message}", "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    private void EditOrderButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (LabOrdersGrid.SelectedItem is not LabOrder order)
            return;

        System.Windows.MessageBox.Show($"Orden {order.Id}\nPaciente: {order.Patient?.FullName ?? order.PatientId.ToString()}\nEstado: {order.Status}\nFecha: {order.RequestDate:yyyy-MM-dd}\nPrioridad: {order.Priority}\nNotas: {order.Notes}", "Detalle de orden de laboratorio", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
    }

    private void ViewResultsButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (LabOrdersGrid.SelectedItem is not LabOrder order)
            return;

        System.Windows.MessageBox.Show($"Resultados registrados: {order.LabResults.Count}\nPruebas solicitadas: {order.LabOrderTests.Count}", "Resultados de laboratorio", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
    }

    private void DeleteOrderButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (LabOrdersGrid.SelectedItem is not LabOrder order)
            return;

        System.Windows.MessageBox.Show($"No se admite la eliminación física de órdenes clínicas. Use el expediente para anular o documentar una adenda. Orden: {order.Id}", "Laboratorio", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
    }

    private void UpdateSummaryLabels()
    {
        TotalOrdersLabel.Text = _allLabOrders.Count.ToString();
        CompletedOrdersLabel.Text = _allLabOrders.Count(o => string.Equals(o.Status, "COMPLETED", StringComparison.OrdinalIgnoreCase)).ToString();
        PendingOrdersLabel.Text = _allLabOrders.Count(o => string.Equals(o.Status, "PENDING", StringComparison.OrdinalIgnoreCase)).ToString();
    }

    private void FilterButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        ApplyFilters();
    }

    private void ClearFilterButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        PatientFilterBox.Text = string.Empty;
        StatusFilterCombo.SelectedIndex = 0;
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        var filtered = _allLabOrders.AsEnumerable();

        var patientFilter = PatientFilterBox.Text.Trim();
        if (!string.IsNullOrWhiteSpace(patientFilter))
        {
            filtered = filtered.Where(order =>
                order.Patient?.FullName?.Contains(patientFilter, StringComparison.OrdinalIgnoreCase) == true ||
                order.PatientId.ToString().Contains(patientFilter, StringComparison.OrdinalIgnoreCase));
        }

        if (StatusFilterCombo.SelectedItem is ComboBoxItem statusItem && statusItem.Content.ToString() != "All")
        {
            var statusValue = statusItem.Content.ToString()!;
            filtered = filtered.Where(order => string.Equals(order.Status, statusValue, StringComparison.OrdinalIgnoreCase));
        }

        LabOrdersGrid.ItemsSource = filtered.ToList();
    }
}
