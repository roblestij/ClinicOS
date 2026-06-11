namespace OS.Application;

public static class Current
{
    public static Guid UserId { get; set; }
    public static string Username { get; set; } = string.Empty;
    public static object? MainWindow { get; set; }
}
