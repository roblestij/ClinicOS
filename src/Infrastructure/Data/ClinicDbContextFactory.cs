using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using OS.Infrastructure.Data;

namespace OS.Infrastructure.Data;

/// <summary>
/// Factory para crear instancias de ClinicDbContext en tiempo de diseño (migraciones EF Core).
/// </summary>
public class ClinicDbContextFactory : IDesignTimeDbContextFactory<ClinicDbContext>
{
    public ClinicDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ClinicDbContext>();
        
        // Usar una cadena de conexión PostgreSQL para tiempo de diseño
        // Esta configuración es solo para generar migraciones, no para runtime
        optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=clinicos_db_design;Username=postgres;Password=design");

        return new ClinicDbContext(optionsBuilder.Options);
    }
}
