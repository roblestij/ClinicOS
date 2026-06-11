namespace OS.Infrastructure.Configuration;

public interface INavigationEditionGate
{
    bool CanNavigate(string navigationTag);
}
