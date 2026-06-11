namespace OS.Application.Interfaces;

public interface IReadOnlyModeService
{
    bool IsReadOnlyMode { get; }
    bool IsDemoMode { get; }
    bool RequiresLicense { get; }
    string Reason { get; }
    event EventHandler? StateChanged;
    void Refresh();
}
