using Microsoft.EntityFrameworkCore;
using OS.Domain.Entities;
using OS.Domain.Enums;

namespace OS.Infrastructure.Data;

/// <summary>
/// DbContext para el dominio de licencias.
/// Almacena: Licencias emitidas, historial, bindings de HWID, eventos.
/// Base de datos: licenses_db
/// Acceso: Append-only para tabla de licencias emitidas
/// </summary>
public sealed class LicenseDbContext : DbContext
{
    public DbSet<IssuedLicense> IssuedLicenses { get; set; } = null!;
    public DbSet<LicenseEvent> LicenseEvents { get; set; } = null!;
    public DbSet<HardwareBinding> HardwareBindings { get; set; } = null!;
    public DbSet<LicenseRequest> LicenseRequests { get; set; } = null!;
    public DbSet<LicenseDistribution> LicenseDistributions { get; set; } = null!;
    public DbSet<LicenseActivationAuditEvent> LicenseActivationAuditEvents { get; set; } = null!;
    public DbSet<DeviceHistory> DeviceHistories { get; set; } = null!;

#pragma warning disable IL2026, IL3050 // EF Core DbContext construction is isolated to the offline license persistence boundary.
    public LicenseDbContext(DbContextOptions<LicenseDbContext> options)
        : base(options)
    {
    }
#pragma warning restore IL2026, IL3050

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configuración de IssuedLicenses (Append-only)
        modelBuilder.Entity<IssuedLicense>(entity =>
        {
            entity.ToTable("issued_licenses");
            entity.HasKey(l => l.Id);

            entity.Property(l => l.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(l => l.LicenseId).HasColumnName("license_id").IsRequired().HasMaxLength(50);
            entity.Property(l => l.MachineFingerprintHash).HasColumnName("machine_fingerprint_hash").IsRequired().HasMaxLength(64);
            entity.Property(l => l.LicenseType).HasColumnName("license_type").IsRequired().HasMaxLength(20);
            entity.Property(l => l.Edition).HasColumnName("edition").IsRequired().HasMaxLength(30);
            entity.Property(l => l.Market).HasColumnName("market").IsRequired().HasMaxLength(10);
            entity.Property(l => l.IssuedAtUtc).HasColumnName("issued_at_utc").IsRequired().HasDefaultValueSql("NOW() AT TIME ZONE 'UTC'");
            entity.Property(l => l.ExpiresAtUtc).HasColumnName("expires_at_utc");
            entity.Property(l => l.IsRevoked).HasColumnName("is_revoked").HasDefaultValue(false);
            entity.Property(l => l.RevokedAtUtc).HasColumnName("revoked_at_utc");

            // Índices
            entity.HasIndex(l => l.MachineFingerprintHash).HasDatabaseName("ix_issued_licenses_hwid");
            entity.HasIndex(l => l.LicenseId).IsUnique().HasDatabaseName("ix_issued_licenses_license_id");
            entity.HasIndex(l => l.IssuedAtUtc).HasDatabaseName("ix_issued_licenses_issued_at");
        });

        // Configuración de LicenseEvents (Auditoría de licencias)
        modelBuilder.Entity<LicenseEvent>(entity =>
        {
            entity.ToTable("license_events");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(e => e.LicenseId).HasColumnName("license_id").IsRequired().HasMaxLength(50);
            entity.Property(e => e.EventType).HasColumnName("event_type").IsRequired().HasMaxLength(30);
            entity.Property(e => e.Details).HasColumnName("details");
            entity.Property(e => e.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired().HasDefaultValueSql("NOW() AT TIME ZONE 'UTC'");

            // Índices
            entity.HasIndex(e => e.LicenseId).HasDatabaseName("ix_license_events_license_id");
            entity.HasIndex(e => e.EventType).HasDatabaseName("ix_license_events_type");
            entity.HasIndex(e => e.CreatedAtUtc).HasDatabaseName("ix_license_events_created_at");
        });

        // Configuración de HardwareBindings
        modelBuilder.Entity<HardwareBinding>(entity =>
        {
            entity.ToTable("hardware_bindings");
            entity.HasKey(h => h.Id);

            entity.Property(h => h.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(h => h.MachineFingerprintHash).HasColumnName("machine_fingerprint_hash").IsRequired().HasMaxLength(64);
            entity.Property(h => h.ComputerName).HasColumnName("computer_name").HasMaxLength(100);
            entity.Property(h => h.CpuId).HasColumnName("cpu_id").HasMaxLength(100);
            entity.Property(h => h.MotherboardId).HasColumnName("motherboard_id").HasMaxLength(100);
            entity.Property(h => h.FirstSeenUtc).HasColumnName("first_seen_utc").IsRequired().HasDefaultValueSql("NOW() AT TIME ZONE 'UTC'");
            entity.Property(h => h.LastSeenUtc).HasColumnName("last_seen_utc");
            entity.Property(h => h.Status).HasColumnName("status").IsRequired();
            entity.Property(h => h.AuthorizedByUserId).HasColumnName("authorized_by_user_id");
            entity.Property(h => h.AuthorizedAtUtc).HasColumnName("authorized_at_utc");
            entity.Property(h => h.GracePeriodStartUtc).HasColumnName("grace_period_start_utc");
            entity.Property(h => h.GracePeriodEndUtc).HasColumnName("grace_period_end_utc");
            entity.Property(h => h.LicenseExpiryUtc).HasColumnName("license_expiry_utc");
            entity.Property(h => h.IsAdminDevice).HasColumnName("is_admin_device").IsRequired().HasDefaultValue(false);

            // Índices
            entity.HasIndex(h => h.MachineFingerprintHash).IsUnique().HasDatabaseName("ix_hardware_bindings_hwid");
            entity.HasIndex(h => h.Status).HasDatabaseName("ix_hardware_bindings_status");
            entity.HasIndex(h => h.IsAdminDevice).HasDatabaseName("ix_hardware_bindings_is_admin_device");
        });

        // Configuración de DeviceHistory
        modelBuilder.Entity<DeviceHistory>(entity =>
        {
            entity.ToTable("device_histories");
            entity.HasKey(d => d.Id);

            entity.Property(d => d.Id).HasColumnName("id").ValueGeneratedOnAdd();
            entity.Property(d => d.HardwareBindingId).HasColumnName("hardware_binding_id").IsRequired();
            entity.Property(d => d.PreviousStatus).HasColumnName("previous_status").IsRequired();
            entity.Property(d => d.NewStatus).HasColumnName("new_status").IsRequired();
            entity.Property(d => d.ChangedByUserId).HasColumnName("changed_by_user_id").IsRequired();
            entity.Property(d => d.Reason).HasColumnName("reason");
            entity.Property(d => d.ChangedAtUtc).HasColumnName("changed_at_utc").IsRequired().HasDefaultValueSql("NOW() AT TIME ZONE 'UTC'");
            entity.Property(d => d.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW() AT TIME ZONE 'UTC'");
            entity.Property(d => d.CreatedBy).HasColumnName("created_by");

            // Índices
            entity.HasIndex(d => d.HardwareBindingId).HasDatabaseName("ix_device_histories_hardware_binding_id");
            entity.HasIndex(d => d.ChangedAtUtc).HasDatabaseName("ix_device_histories_changed_at");
            entity.HasIndex(d => new { d.HardwareBindingId, d.ChangedAtUtc })
                .HasDatabaseName("ix_device_histories_binding_changed")
                .IsDescending();
        });

        modelBuilder.Entity<LicenseRequest>(entity =>
        {
            entity.ToTable("license_activation_requests");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.HwidHash).IsRequired().HasMaxLength(128);
            entity.Property(r => r.Source).HasConversion<string>().HasMaxLength(30);
            entity.Property(r => r.Status).HasConversion<string>().HasMaxLength(30);
            entity.Property(r => r.ClinicName).HasMaxLength(200);
            entity.Property(r => r.RequesterName).HasMaxLength(200);
            entity.Property(r => r.RequesterEmail).HasMaxLength(200);
            entity.Property(r => r.ContactPhone).HasMaxLength(80);
            entity.Property(r => r.ComputerName).HasMaxLength(120);
            entity.Property(r => r.NetworkAddress).HasMaxLength(120);
            entity.Property(r => r.GeneratedKeyFileName).HasMaxLength(260);
            entity.HasIndex(r => r.HwidHash).HasDatabaseName("ix_license_activation_requests_hwid");
            entity.HasIndex(r => r.Status).HasDatabaseName("ix_license_activation_requests_status");
        });

        modelBuilder.Entity<LicenseDistribution>(entity =>
        {
            entity.ToTable("license_distributions");
            entity.HasKey(d => d.Id);
            entity.Property(d => d.HwidHash).IsRequired().HasMaxLength(128);
            entity.Property(d => d.DistributionMethod).HasMaxLength(80);
            entity.Property(d => d.LicenseKeyFileName).HasMaxLength(260);
            entity.Property(d => d.LicenseKeyContent);
            entity.HasIndex(d => d.HwidHash).HasDatabaseName("ix_license_distributions_hwid");
            entity.HasIndex(d => d.RequestId).HasDatabaseName("ix_license_distributions_request_id");
        });

        modelBuilder.Entity<LicenseActivationAuditEvent>(entity =>
        {
            entity.ToTable("license_activation_audit_events");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EventType).IsRequired().HasMaxLength(80);
            entity.Property(e => e.Actor).IsRequired().HasMaxLength(120);
            entity.Property(e => e.HwidHash).HasMaxLength(128);
            entity.Property(e => e.DetailsJson).IsRequired();
            entity.Property(e => e.PreviousHash).HasMaxLength(128);
            entity.Property(e => e.EventHash).IsRequired().HasMaxLength(128);
            entity.HasIndex(e => e.RequestId).HasDatabaseName("ix_license_activation_audit_events_request_id");
            entity.HasIndex(e => e.EventHash).IsUnique().HasDatabaseName("ix_license_activation_audit_events_hash");
        });
    }
}

/// <summary>
/// Entidad que representa una licencia emitida. Append-only.
/// </summary>
public class IssuedLicense
{
    public int Id { get; set; }
    public string LicenseId { get; set; } = string.Empty;
    public string MachineFingerprintHash { get; set; } = string.Empty;
    public string LicenseType { get; set; } = string.Empty;
    public string Edition { get; set; } = string.Empty;
    public string Market { get; set; } = string.Empty;
    public DateTime IssuedAtUtc { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public bool IsRevoked { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
}

/// <summary>
/// Entidad que registra eventos de licencias.
/// </summary>
public class LicenseEvent
{
    public int Id { get; set; }
    public string LicenseId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty; // "Issued", "Validated", "Renewed", "Revoked", "Expired"
    public string? Details { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>
/// Entidad que mapea HWID a información de hardware con estado de dispositivo.
/// Aggregate root para dispositivos autorizados.
/// </summary>
public class HardwareBinding
{
    public int Id { get; set; }
    public string MachineFingerprintHash { get; set; } = string.Empty;
    public string? ComputerName { get; set; }
    public string? CpuId { get; set; }
    public string? MotherboardId { get; set; }
    public DateTime FirstSeenUtc { get; set; }
    public DateTime? LastSeenUtc { get; set; }
    public DeviceStatus Status { get; set; } = DeviceStatus.Pending;
    public Guid? AuthorizedByUserId { get; set; }
    public DateTime? AuthorizedAtUtc { get; set; }
    public DateTime? GracePeriodStartUtc { get; set; }
    public DateTime? GracePeriodEndUtc { get; set; }
    public DateTime? LicenseExpiryUtc { get; set; }
    public bool IsAdminDevice { get; set; } = false;
}

public class LicenseActivationAuditEvent
{
    public Guid Id { get; set; }
    public Guid? RequestId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Actor { get; set; } = string.Empty;
    public string? HwidHash { get; set; }
    public string DetailsJson { get; set; } = "{}";
    public DateTime CreatedAtUtc { get; set; }
    public string PreviousHash { get; set; } = string.Empty;
    public string EventHash { get; set; } = string.Empty;
}
