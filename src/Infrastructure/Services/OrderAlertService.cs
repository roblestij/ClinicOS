using Microsoft.EntityFrameworkCore;
using OS.Application.Interfaces;
using OS.Domain.Entities;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Services;

/// <summary>
/// Implementación del servicio de gestión de alertas y etiquetas.
/// </summary>
public class OrderAlertService : IOrderAlertService
{
    private readonly ClinicDbContext _dbContext;
    private readonly IAuditService _auditService;

    public OrderAlertService(ClinicDbContext dbContext, IAuditService auditService)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
    }

    public async Task<Guid> CreateOrderAlertAsync(OrderAlert alert)
    {
        if (alert == null)
            throw new ArgumentNullException(nameof(alert));

        _dbContext.OrderAlerts.Add(alert);
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "ORDER_ALERT",
            "ALERT_CREATED",
            $"Order alert created: {alert.OrderType} - {alert.OrderId}",
            alert.CreatedByUserId.ToString());

        return alert.Id;
    }

    public async Task<IEnumerable<OrderAlert>> GetAlertsByHwidAsync(string hwidHash)
    {
        var alerts = await _dbContext.OrderAlerts
            .Where(a => a.HwidHash == hwidHash)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
        
        await _auditService.LogInfoAsync(
            "ORDER_ALERT",
            "ALERTS_BY_HWID_READ",
            $"Alerts queried by HWID: {hwidHash}. Count: {alerts.Count}.",
            null);
        
        return alerts;
    }

    public async Task<IEnumerable<OrderAlert>> GetAlertsByStatusAsync(string status)
    {
        var alerts = await _dbContext.OrderAlerts
            .Where(a => a.Status == status)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
        
        await _auditService.LogInfoAsync(
            "ORDER_ALERT",
            "ALERTS_BY_STATUS_READ",
            $"Alerts queried by status: {status}. Count: {alerts.Count}.",
            null);
        
        return alerts;
    }

    public async Task<IEnumerable<OrderAlert>> GetAlertsByOrderTypeAsync(string orderType)
    {
        var alerts = await _dbContext.OrderAlerts
            .Where(a => a.OrderType == orderType)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
        
        await _auditService.LogInfoAsync(
            "ORDER_ALERT",
            "ALERTS_BY_TYPE_READ",
            $"Alerts queried by order type: {orderType}. Count: {alerts.Count}.",
            null);
        
        return alerts;
    }

    public async Task AcknowledgeAlertAsync(Guid alertId, Guid userId)
    {
        var alert = await _dbContext.OrderAlerts.FindAsync(alertId);
        if (alert == null)
            throw new ArgumentException($"Alert not found: {alertId}");

        alert.Status = "Acknowledged";
        alert.AcknowledgedAt = DateTime.UtcNow;
        alert.AssignedToUserId = userId;

        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "ORDER_ALERT",
            "ALERT_ACKNOWLEDGED",
            $"Alert {alertId} acknowledged by user {userId}.",
            userId.ToString());
    }

    public async Task CompleteAlertAsync(Guid alertId, Guid userId)
    {
        var alert = await _dbContext.OrderAlerts.FindAsync(alertId);
        if (alert == null)
            throw new ArgumentException($"Alert not found: {alertId}");

        alert.Status = "Completed";
        alert.CompletedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "ORDER_ALERT",
            "ALERT_COMPLETED",
            $"Alert {alertId} completed by user {userId}.",
            userId.ToString());
    }

    public async Task CancelAlertAsync(Guid alertId, Guid userId, string reason)
    {
        var alert = await _dbContext.OrderAlerts.FindAsync(alertId);
        if (alert == null)
            throw new ArgumentException($"Alert not found: {alertId}");

        alert.Status = "Cancelled";
        alert.CompletedAt = DateTime.UtcNow;
        alert.AdditionalData = $"Cancelled by {userId}. Reason: {reason}";

        await _dbContext.SaveChangesAsync();

        await _auditService.LogWarningAsync(
            "ORDER_ALERT",
            "ALERT_CANCELLED",
            $"Alert {alertId} cancelled by user {userId}. Reason: {reason}.",
            userId.ToString());
    }

    public async Task AddTagToAlertAsync(Guid alertId, OrderTag tag)
    {
        if (tag == null)
            throw new ArgumentNullException(nameof(tag));

        var alert = await _dbContext.OrderAlerts.FindAsync(alertId);
        if (alert == null)
            throw new ArgumentException($"Alert not found: {alertId}");

        tag.OrderAlertId = alertId;
        _dbContext.OrderTags.Add(tag);
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "ORDER_ALERT",
            "TAG_ADDED",
            $"Tag '{tag.Name}' added to alert {alertId}.",
            null);
    }

    public async Task RemoveTagFromAlertAsync(Guid alertId, Guid tagId)
    {
        var tag = await _dbContext.OrderTags.FindAsync(tagId);
        if (tag == null || tag.OrderAlertId != alertId)
            throw new ArgumentException($"Tag not found or not associated with alert: {tagId}");

        _dbContext.OrderTags.Remove(tag);
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "ORDER_ALERT",
            "TAG_REMOVED",
            $"Tag {tagId} removed from alert {alertId}.",
            null);
    }

    public async Task AdvanceWorkflowAsync(Guid workflowId, string newState, Guid userId)
    {
        var workflow = await _dbContext.OrderWorkflows.FindAsync(workflowId);
        if (workflow == null)
            throw new ArgumentException($"Workflow not found: {workflowId}");

        var oldState = workflow.CurrentState;
        workflow.CurrentState = newState;

        // Actualizar historial de estados
        var history = System.Text.Json.JsonSerializer.Deserialize<List<StateChange>>(workflow.StateHistory ?? "[]") ?? new List<StateChange>();
        history.Add(new StateChange
        {
            FromState = oldState,
            ToState = newState,
            ChangedAt = DateTime.UtcNow,
            ChangedByUserId = userId
        });
        workflow.StateHistory = System.Text.Json.JsonSerializer.Serialize(history);

        if (newState == "Completed")
        {
            workflow.CompletedAt = DateTime.UtcNow;
        }

        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "WORKFLOW",
            "WORKFLOW_ADVANCED",
            $"Workflow {workflowId} advanced from {oldState} to {newState} by user {userId}.",
            userId.ToString());
    }

    public async Task<IEnumerable<ConsultorioBilling>> GetBillingByConsultorioAsync(string hwidHash, DateTime? startDate = null, DateTime? endDate = null)
    {
        var query = _dbContext.ConsultorioBillings.Where(b => b.HwidHash == hwidHash);

        if (startDate.HasValue)
            query = query.Where(b => b.CreatedAt >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(b => b.CreatedAt <= endDate.Value);

        var billings = await query.OrderByDescending(b => b.CreatedAt).ToListAsync();
        
        await _auditService.LogInfoAsync(
            "BILLING",
            "BILLING_BY_CONSULTORIO_READ",
            $"Billing queried for HWID: {hwidHash}. Count: {billings.Count}. DateRange: {startDate?.ToString() ?? "all"} - {endDate?.ToString() ?? "all"}.",
            null);
        
        return billings;
    }

    public async Task<Guid> CreateConsultorioBillingAsync(ConsultorioBilling billing)
    {
        if (billing == null)
            throw new ArgumentNullException(nameof(billing));

        billing.ValidateForPersistence();

        // Calcular subtotal, tax y total
        billing.Subtotal = billing.Quantity * billing.UnitPrice - billing.Discount;
        if (billing.Subtotal < 0)
            throw new InvalidOperationException("Billing subtotal cannot be negative.");

        billing.Tax = billing.Subtotal * 0.16m; // 16% IVA
        billing.Total = billing.Subtotal + billing.Tax;

        _dbContext.ConsultorioBillings.Add(billing);
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "BILLING",
            "BILLING_CREATED",
            $"Consultorio billing created: HWID={billing.HwidHash}, OrderId={billing.OrderId}, Total={billing.Total}.",
            null);

        return billing.Id;
    }

    private void ValidateBillingRecord(ConsultorioBilling billing)
    {
        if (billing == null)
            throw new ArgumentNullException(nameof(billing));

        billing.ValidateForPersistence();

        if (billing.BillingStatus.Equals("Paid", StringComparison.OrdinalIgnoreCase) && !billing.PaidAt.HasValue)
            throw new InvalidOperationException("Paid billing must include a payment timestamp.");
    }

    public async Task<IEnumerable<ServiceCatalog>> GetServiceCatalogByHwidAsync(string hwidHash)
    {
        var services = await _dbContext.ServiceCatalogs
            .Where(s => s.HwidHash == hwidHash && s.IsActive)
            .OrderBy(s => s.Name)
            .ToListAsync();
        
        await _auditService.LogInfoAsync(
            "SERVICE_CATALOG",
            "SERVICES_BY_HWID_READ",
            $"Service catalog queried for HWID: {hwidHash}. Count: {services.Count}.",
            null);
        
        return services;
    }

    public async Task UpdateConsultorioBillingAsync(ConsultorioBilling billing)
    {
        if (billing == null)
            throw new ArgumentNullException(nameof(billing));

        var existing = await _dbContext.ConsultorioBillings.FindAsync(billing.Id);
        if (existing == null)
            throw new ArgumentException($"Billing record not found: {billing.Id}");

        existing.HwidHash = billing.HwidHash;
        existing.ConsultorioName = billing.ConsultorioName;
        existing.OrderId = billing.OrderId;
        existing.OrderType = billing.OrderType;
        existing.ServiceCatalogId = billing.ServiceCatalogId;
        existing.ServiceCatalog = billing.ServiceCatalog;
        existing.Quantity = billing.Quantity;
        existing.UnitPrice = billing.UnitPrice;
        existing.Discount = billing.Discount;
        existing.Subtotal = billing.Quantity * billing.UnitPrice - billing.Discount;
        if (existing.Subtotal < 0)
            throw new InvalidOperationException("Billing subtotal cannot be negative.");

        existing.Tax = existing.Subtotal * 0.16m;
        existing.Total = existing.Subtotal + existing.Tax;
        existing.BillingStatus = billing.BillingStatus;
        existing.PatientId = billing.PatientId;
        existing.DoctorId = billing.DoctorId;
        existing.PaidAt = billing.PaidAt;
        existing.BilledAt = billing.BilledAt;

        ValidateBillingRecord(existing);

        _dbContext.ConsultorioBillings.Update(existing);
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "BILLING",
            "BILLING_UPDATED",
            $"Consultorio billing updated: HWID={existing.HwidHash}, BillingId={existing.Id}, Total={existing.Total}.",
            null);
    }

    public async Task<Guid> AddServiceToCatalogAsync(ServiceCatalog service)
    {
        if (service == null)
            throw new ArgumentNullException(nameof(service));

        _dbContext.ServiceCatalogs.Add(service);
        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "SERVICE_CATALOG",
            "SERVICE_ADDED",
            $"Service '{service.Name}' added to catalog for HWID: {service.HwidHash}.",
            null);

        return service.Id;
    }

    public async Task UpdateServiceCatalogAsync(ServiceCatalog service)
    {
        if (service == null)
            throw new ArgumentNullException(nameof(service));

        var existing = await _dbContext.ServiceCatalogs.FindAsync(service.Id);
        if (existing == null)
            throw new ArgumentException($"Service not found: {service.Id}");

        existing.Name = service.Name;
        existing.Code = service.Code;
        existing.Description = service.Description;
        existing.ServiceType = service.ServiceType;
        existing.BasePrice = service.BasePrice;
        existing.Currency = service.Currency;
        existing.IsActive = service.IsActive;
        existing.RequiresAuthorization = service.RequiresAuthorization;
        existing.Unit = service.Unit;
        existing.TaxRate = service.TaxRate;
        existing.Category = service.Category;
        existing.UpdatedAt = DateTime.UtcNow;
        existing.AdditionalData = service.AdditionalData;

        await _dbContext.SaveChangesAsync();

        await _auditService.LogInfoAsync(
            "SERVICE_CATALOG",
            "SERVICE_UPDATED",
            $"Service '{service.Name}' (ID: {service.Id}) updated in catalog.",
            null);
    }

    private class StateChange
    {
        public string FromState { get; set; } = string.Empty;
        public string ToState { get; set; } = string.Empty;
        public DateTime ChangedAt { get; set; }
        public Guid ChangedByUserId { get; set; }
    }
}
