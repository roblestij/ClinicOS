namespace OS.Domain.Entities;

public static class SurgicalWorkflowStatus
{
    public const string Programada = "PROGRAMADA";
    public const string Confirmada = "CONFIRMADA";
    public const string Preparacion = "PREPARACION";
    public const string TimeOut = "TIME_OUT";
    public const string Procedimiento = "PROCEDIMIENTO";
    public const string SignOut = "SIGN_OUT";
    public const string Finalizada = "FINALIZADA";
    public const string Cancelada = "CANCELADA";

    public const string EnPreparacion = Preparacion;
    public const string EnProcedimiento = Procedimiento;

    public static bool IsTerminal(string status) =>
        string.Equals(status, Finalizada, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(status, Cancelada, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(status, "CANCELLED", StringComparison.OrdinalIgnoreCase);
}
