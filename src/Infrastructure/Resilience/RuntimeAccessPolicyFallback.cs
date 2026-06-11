using OS.Domain.Interfaces;

namespace ClinicOS.Resilience;

public sealed class RuntimeAccessPolicyFallback : IRuntimeAccessPolicy
{
    private readonly IRuntimeAccessPolicy _primary;
    private bool _degraded;
    private string _degradationReason = string.Empty;

    public RuntimeAccessPolicyFallback(IRuntimeAccessPolicy primary)
    {
        _primary = primary ?? throw new ArgumentNullException(nameof(primary));
    }

    public bool IsReadOnly => _degraded || _primary.IsReadOnly;

    public SystemAccessState AccessState => IsReadOnly ? SystemAccessState.ReadOnly : _primary.AccessState;

    public string Reason => _degraded
        ? $"Modo solo lectura degradado: {_degradationReason}"
        : _primary.Reason;

    public void DemandWriteAccess()
    {
        if (IsReadOnly)
            throw new InvalidOperationException(Reason);
    }

    public void Degrade(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            reason = "Degradación de resiliencia sin motivo específico.";

        _degraded = true;
        _degradationReason = reason;
    }
}
