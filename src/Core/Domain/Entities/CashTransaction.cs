using OS.Domain.Common;

namespace OS.Domain.Entities;

/// <summary>
/// Transacción de caja.
/// Registra ingresos y egresos de dinero en la caja registradora.
/// </summary>
public class CashTransaction : AggregateRoot
{
    /// <summary>
    /// ID de la sesión de caja.
    /// </summary>
    public Guid CashRegisterSessionId { get; set; }

    /// <summary>
    /// Tipo de transacción (SALE, REFUND, DEPOSIT, WITHDRAWAL, ADJUSTMENT).
    /// </summary>
    public string TransactionType { get; set; } = string.Empty;

    /// <summary>
    /// Monto de la transacción.
    /// </summary>
    public decimal Amount { get; set; }

    /// <summary>
    /// Método de pago (CASH, CARD, TRANSFER).
    /// </summary>
    public string PaymentMethod { get; set; } = string.Empty;

    /// <summary>
    /// Referencia (número de factura, recibo, etc.).
    /// </summary>
    public string? Reference { get; set; }

    /// <summary>
    /// Descripción de la transacción.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// ID del paciente asociado (opcional).
    /// </summary>
    public Guid? PatientId { get; set; }

    /// <summary>
    /// ID del usuario que realizó la transacción.
    /// </summary>
    public Guid PerformedBy { get; set; }

    /// <summary>
    /// Fecha y hora de la transacción.
    /// </summary>
    public DateTime TransactionTime { get; set; }

    /// <summary>
    /// Sessión de caja asociada (navegación).
    /// </summary>
    public CashRegisterSession? CashRegisterSession { get; set; }

    /// <summary>
    /// Paciente asociado (navegación).
    /// </summary>
    public Patient? Patient { get; set; }

    /// <summary>
    /// Verifica si es una transacción de ingreso.
    /// </summary>
    public bool IsIncome => TransactionType == "SALE" || TransactionType == "DEPOSIT";

    /// <summary>
    /// Verifica si es una transacción de egreso.
    /// </summary>
    public bool IsExpense => TransactionType == "REFUND" || TransactionType == "WITHDRAWAL" || TransactionType == "ADJUSTMENT";
}
