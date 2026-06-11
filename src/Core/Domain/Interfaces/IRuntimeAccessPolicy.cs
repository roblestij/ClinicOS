namespace OS.Domain.Interfaces;

/// <summary>
/// Estados de acceso del sistema.
/// </summary>
public enum SystemAccessState
{
    Active,
    ReadOnly
}

public interface IRuntimeAccessPolicy
{
    bool IsReadOnly { get; }
    SystemAccessState AccessState { get; }
    string Reason { get; }
    void DemandWriteAccess();
}
