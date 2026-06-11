using OS.Domain.Entities;

namespace OS.Application.Interfaces;

/// <summary>
/// Servicio de gestión de alertas y etiquetas para órdenes entre módulos.
/// </summary>
public interface IOrderAlertService
{
    /// <summary>
    /// Crea una nueva alerta de orden.
    /// </summary>
    Task<Guid> CreateOrderAlertAsync(OrderAlert alert);
    
    /// <summary>
    /// Obtiene alertas por HWID.
    /// </summary>
    Task<IEnumerable<OrderAlert>> GetAlertsByHwidAsync(string hwidHash);
    
    /// <summary>
    /// Obtiene alertas por estado.
    /// </summary>
    Task<IEnumerable<OrderAlert>> GetAlertsByStatusAsync(string status);
    
    /// <summary>
    /// Obtiene alertas por tipo de orden.
    /// </summary>
    Task<IEnumerable<OrderAlert>> GetAlertsByOrderTypeAsync(string orderType);
    
    /// <summary>
    /// Reconoce una alerta.
    /// </summary>
    Task AcknowledgeAlertAsync(Guid alertId, Guid userId);
    
    /// <summary>
    /// Completa una alerta.
    /// </summary>
    Task CompleteAlertAsync(Guid alertId, Guid userId);
    
    /// <summary>
    /// Cancela una alerta.
    /// </summary>
    Task CancelAlertAsync(Guid alertId, Guid userId, string reason);
    
    /// <summary>
    /// Agrega una etiqueta a una alerta.
    /// </summary>
    Task AddTagToAlertAsync(Guid alertId, OrderTag tag);
    
    /// <summary>
    /// Elimina una etiqueta de una alerta.
    /// </summary>
    Task RemoveTagFromAlertAsync(Guid alertId, Guid tagId);
    
    /// <summary>
    /// Avanza el flujo de trabajo de una orden.
    /// </summary>
    Task AdvanceWorkflowAsync(Guid workflowId, string newState, Guid userId);
    
    /// <summary>
    /// Obtiene el historial de facturación por consultorio.
    /// </summary>
    Task<IEnumerable<ConsultorioBilling>> GetBillingByConsultorioAsync(string hwidHash, DateTime? startDate = null, DateTime? endDate = null);
    
    /// <summary>
    /// Crea un registro de facturación por consultorio.
    /// </summary>
    Task<Guid> CreateConsultorioBillingAsync(ConsultorioBilling billing);
    
    /// <summary>
    /// Obtiene el catálogo de servicios por HWID.
    /// </summary>
    Task<IEnumerable<ServiceCatalog>> GetServiceCatalogByHwidAsync(string hwidHash);
    
    /// <summary>
    /// Actualiza un registro de facturación por consultorio.
    /// </summary>
    Task UpdateConsultorioBillingAsync(ConsultorioBilling billing);

    /// <summary>
    
    /// <summary>
    /// Actualiza un servicio del catálogo.
    /// </summary>
    Task UpdateServiceCatalogAsync(ServiceCatalog service);
}
