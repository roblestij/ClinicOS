using System.Linq;
using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using OS.Application.Interfaces;
using OS.Domain.Entities;

namespace OS.Presentation.UI.Views;

/// <summary>
/// Página para gestión de órdenes de imagenología.
/// Permite programar, rastrear y visualizar órdenes de imágenes médicas.
/// Integra con DICOM para archivos de imagen y reporting.
/// </summary>
public partial class ImagingOrdersPage : Page
{
    private readonly IImagingOrderService _imagingOrderService;
    private readonly IAuditService _auditService;
    private IReadOnlyList<ImagingOrder> _allImagingOrders = Array.Empty<ImagingOrder>();

    public ImagingOrdersPage()
    {
        InitializeComponent();
        _imagingOrderService = App.ServiceProvider.GetRequiredService<IImagingOrderService>();
        _auditService = App.ServiceProvider.GetRequiredService<IAuditService>();
    }

    private async void Page_Loaded(object sender, System.Windows.RoutedEventArgs e)
    {
        try
        {
            await LoadImagingOrdersAsync();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"Error al cargar órdenes de imagenología: {ex.Message}",
                "Error",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
    }

    private async Task LoadImagingOrdersAsync()
    {
        try
        {
            _allImagingOrders = await _imagingOrderService.GetRecentOrdersAsync();
            ImagingOrdersGrid.ItemsSource = _allImagingOrders;
            UpdateSummaryLabels();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(ex.Message, "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    private async void NewOrderButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (ImagingOrdersGrid.SelectedItem is not ImagingOrder selectedOrder)
        {
            System.Windows.MessageBox.Show("Seleccione una orden existente para generar una orden de seguimiento de imagenología.", "Imagenología", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
            return;
        }

        try
        {
            var followUpOrder = new ImagingOrder
            {
                PatientId = selectedOrder.PatientId,
                RequestingPhysicianId = selectedOrder.RequestingPhysicianId,
                RequestDate = DateTime.UtcNow,
                Status = "PENDING",
                Priority = "ROUTINE",
                ClinicalIndication = selectedOrder.ClinicalIndication,
                Notes = "Orden de seguimiento generada desde la consola de imagenología."
            };

            await _imagingOrderService.CreateOrderAsync(followUpOrder, Array.Empty<Guid>(), OS.Application.Current.UserId);
            await _auditService.LogInfoAsync("IMAGING_ORDER", "FOLLOW_UP_CREATED", $"Follow-up imaging order created for patient {selectedOrder.PatientId} from order {selectedOrder.Id}.", OS.Application.Current.UserId);
            await LoadImagingOrdersAsync();
            System.Windows.MessageBox.Show($"Orden de imagenología creada: {followUpOrder.Id}", "Imagenología", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Error creando orden de imagenología: {ex.Message}", "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    private void EditOrderButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (ImagingOrdersGrid.SelectedItem is not ImagingOrder order)
            return;

        System.Windows.MessageBox.Show($"Orden {order.Id}\nPaciente: {order.Patient?.FullName ?? order.PatientId.ToString()}\nEstado: {order.Status}\nFecha programada: {order.ScheduledDate:yyyy-MM-dd HH:mm}\nNotas: {order.Notes}", "Detalle de orden de imagenología", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
    }

    private void ViewImagesButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (ImagingOrdersGrid.SelectedItem is not ImagingOrder order)
            return;

        System.Windows.MessageBox.Show($"Orden {order.Id}\nEstado: {order.Status}\nEstudio programado: {order.ScheduledDate:yyyy-MM-dd HH:mm}", "Visor DICOM", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
    }

    private void ViewReportButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (ImagingOrdersGrid.SelectedItem is not ImagingOrder order)
            return;

        System.Windows.MessageBox.Show($"Reportes registrados: {order.ImagingResults.Count}\nEstudios solicitados: {order.ImagingOrderStudies.Count}", "Reporte radiológico", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
    }

    private void DeleteOrderButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        if (ImagingOrdersGrid.SelectedItem is not ImagingOrder order)
            return;

        System.Windows.MessageBox.Show($"No se admite la eliminación física de órdenes clínicas. Use el expediente para anular o documentar una adenda. Orden: {order.Id}", "Imagenología", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
    }

    private void UpdateSummaryLabels()
    {
        TotalOrdersLabel.Text = _allImagingOrders.Count.ToString();
        ScheduledLabel.Text = _allImagingOrders.Count(o => string.Equals(o.Status, "SCHEDULED", StringComparison.OrdinalIgnoreCase)).ToString();
        CompletedLabel.Text = _allImagingOrders.Count(o => string.Equals(o.Status, "COMPLETED", StringComparison.OrdinalIgnoreCase)).ToString();
    }

    private void FilterButton_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        ApplyFilters();
    }

    private void ApplyFilters()
    {
        var filtered = _allImagingOrders.AsEnumerable();

        if (StudyTypeCombo.SelectedItem is ComboBoxItem studyItem && studyItem.Content.ToString() != "All")
        {
            var typeValue = studyItem.Content.ToString()!;
            filtered = filtered.Where(order => order.ImagingOrderStudies.Any(study =>
                string.Equals(study.ImagingStudy?.Modality, typeValue, StringComparison.OrdinalIgnoreCase)));
        }

        if (StatusFilterCombo.SelectedItem is ComboBoxItem statusItem && statusItem.Content.ToString() != "All")
        {
            var statusValue = statusItem.Content.ToString()!;
            filtered = filtered.Where(order => string.Equals(order.Status, statusValue, StringComparison.OrdinalIgnoreCase));
        }

        var patientFilter = PatientFilterBox.Text.Trim();
        if (!string.IsNullOrWhiteSpace(patientFilter))
        {
            filtered = filtered.Where(order =>
                order.Patient?.FullName?.Contains(patientFilter, StringComparison.OrdinalIgnoreCase) == true ||
                order.PatientId.ToString().Contains(patientFilter, StringComparison.OrdinalIgnoreCase));
        }

        ImagingOrdersGrid.ItemsSource = filtered.ToList();
    }
}
