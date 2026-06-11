using Microsoft.EntityFrameworkCore;
using OS.Domain.Entities;
using OS.Domain.Interoperability;
using OS.Domain.Migration;
using OS.Domain.Interfaces;
using OS.Domain.Terminology;

namespace OS.Infrastructure.Data;

/// <summary>
/// DbContext unificado para el dominio clínico-administrativo.
/// Almacena: Pacientes, expedientes, citas, usuarios, RBAC, comercio, auditoría operativa y cumplimiento.
/// Base de datos: clinicos_db (PostgreSQL portable embebido).
/// </summary>
public sealed class ClinicDbContext : DbContext, IApplicationDbContext
{
    private readonly IRuntimeAccessPolicy? _runtimeAccessPolicy;
    private readonly IEncryptionService? _encryptionService;

    public DbSet<Patient> Patients { get; set; } = null!;
    public DbSet<MedicalRecord> MedicalRecords { get; set; } = null!;
    public DbSet<ClinicalEncounter> ClinicalEncounters { get; set; } = null!;
    public DbSet<ClinicalAlert> ClinicalAlerts { get; set; } = null!;
    public DbSet<ClinicalRule> ClinicalRules { get; set; } = null!;
    public DbSet<ClinicalRuleCondition> ClinicalRuleConditions { get; set; } = null!;
    public DbSet<ClinicalRuleAction> ClinicalRuleActions { get; set; } = null!;
    public DbSet<PatientAllergy> PatientAllergies { get; set; } = null!;
    public DbSet<PatientChronicCondition> PatientChronicConditions { get; set; } = null!;
    public DbSet<PatientActiveProblem> PatientActiveProblems { get; set; } = null!;
    public DbSet<PatientActiveMedication> PatientActiveMedications { get; set; } = null!;
    public DbSet<PatientFamilyHistory> PatientFamilyHistories { get; set; } = null!;
    public DbSet<PatientImmunization> PatientImmunizations { get; set; } = null!;
    public DbSet<SpecialtyProfile> SpecialtyProfiles { get; set; } = null!;
    public DbSet<ClinicalTemplate> ClinicalTemplates { get; set; } = null!;
    public DbSet<EncounterExtension> EncounterExtensions { get; set; } = null!;
    public DbSet<ClinicalAmendment> ClinicalAmendments { get; set; } = null!;
    public DbSet<Appointment> Appointments { get; set; } = null!;
    public DbSet<PasswordHistory> PasswordHistories { get; set; } = null!;
    public DbSet<LoginAttempt> LoginAttempts { get; set; } = null!;
    public DbSet<SecurityQuestion> SecurityQuestions { get; set; } = null!;
    public DbSet<Role> Roles { get; set; } = null!;
    public DbSet<Permission> Permissions { get; set; } = null!;
    public DbSet<RolePermission> RolePermissions { get; set; } = null!;
    public DbSet<UserRole> UserRoles { get; set; } = null!;
    public DbSet<User> Users { get; set; } = null!;
    public DbSet<AccessLog> AccessLogs { get; set; } = null!;
    public DbSet<UserSession> UserSessions { get; set; } = null!;
    public DbSet<AdminRegistration> AdminRegistrations { get; set; } = null!;
    public DbSet<OrganizationSettings> OrganizationSettings { get; set; } = null!;
    public DbSet<LicenseDistribution> LicenseDistributions { get; set; } = null!;
    public DbSet<LicenseRequest> LicenseRequests { get; set; } = null!;
    public DbSet<Specialty> Specialties { get; set; } = null!;
    public DbSet<DoctorTitle> DoctorTitles { get; set; } = null!;
    public DbSet<OS.Domain.Entities.License> Licenses { get; set; } = null!;
    public DbSet<OS.Domain.Entities.HardwareBinding> HardwareBindings { get; set; } = null!;
    public DbSet<ModuleConfiguration> ModuleConfigurations { get; set; } = null!;
    public DbSet<ReceptionRecord> ReceptionRecords { get; set; } = null!;
    public DbSet<InpatientAdmission> InpatientAdmissions { get; set; } = null!;
    public DbSet<ResourceAllocation> ResourceAllocations { get; set; } = null!;
    public DbSet<MedicationDosageTable> MedicationDosageTables { get; set; } = null!;
    public DbSet<MedicationInventory> MedicationInventories { get; set; } = null!;
    public DbSet<BillingConcept> BillingConcepts { get; set; } = null!;
    public DbSet<PaymentRecord> PaymentRecords { get; set; } = null!;
    public DbSet<CashRegisterSession> CashRegisterSessions { get; set; } = null!;
    public DbSet<CashTransaction> CashTransactions { get; set; } = null!;
    public DbSet<LabTest> LabTests { get; set; } = null!;
    public DbSet<LabOrder> LabOrders { get; set; } = null!;
    public DbSet<LabOrderTest> LabOrderTests { get; set; } = null!;
    public DbSet<LabResult> LabResults { get; set; } = null!;
    public DbSet<ImagingStudy> ImagingStudies { get; set; } = null!;
    public DbSet<ImagingOrder> ImagingOrders { get; set; } = null!;
    public DbSet<ImmutableAuditLog> ImmutableAuditLogs { get; set; } = null!;
    public DbSet<AccessAuditRecord> AccessAuditRecords { get; set; } = null!;
    public DbSet<PrintAuditRecord> PrintAuditRecords { get; set; } = null!;
    public DbSet<AuditBlockchain> AuditBlockchain { get; set; } = null!;
    public DbSet<OrderAlert> OrderAlerts { get; set; } = null!;
    public DbSet<OrderTag> OrderTags { get; set; } = null!;
    public DbSet<OrderWorkflow> OrderWorkflows { get; set; } = null!;
    public DbSet<ServiceCatalog> ServiceCatalogs { get; set; } = null!;
    public DbSet<ConsultorioBilling> ConsultorioBillings { get; set; } = null!;
    public DbSet<ImagingOrderStudy> ImagingOrderStudies { get; set; } = null!;
    public DbSet<ImagingResult> ImagingResults { get; set; } = null!;
    public DbSet<Surgery> Surgeries { get; set; } = null!;
    public DbSet<SurgerySchedule> SurgerySchedules { get; set; } = null!;
    public DbSet<SurgeryScheduleProcedure> SurgeryScheduleProcedures { get; set; } = null!;
    public DbSet<EmergencyVisit> EmergencyVisits { get; set; } = null!;
    public DbSet<UserPreferences> UserPreferences { get; set; } = null!;
    public DbSet<HelpArticle> HelpArticles { get; set; } = null!;
    public DbSet<FAQ> FAQs { get; set; } = null!;
    public DbSet<WarehouseProduct> WarehouseProducts { get; set; } = null!;
    public DbSet<ProductBatch> ProductBatches { get; set; } = null!;
public DbSet<Invoice> Invoices { get; set; } = null!;
    public DbSet<StockMovement> StockMovements { get; set; } = null!;
    public DbSet<PrescriptionDispensing> PrescriptionDispensings { get; set; } = null!;
    public DbSet<PrintJob> PrintJobs { get; set; } = null!;
    public DbSet<Product> Products { get; set; } = null!;
    public DbSet<Sale> Sales { get; set; } = null!;
    public DbSet<SaleItem> SaleItems { get; set; } = null!;
    public DbSet<AuditLog> AuditLogs { get; set; } = null!;
    public DbSet<ConsentRecord> ConsentRecords { get; set; } = null!;
    public DbSet<ArcoRequest> ArcoRequests { get; set; } = null!;
    public DbSet<PatientConsent> PatientConsents { get; set; } = null!;
    public DbSet<PrivacyNoticeAcceptance> PrivacyNoticeAcceptances { get; set; } = null!;
    public DbSet<PurchaseOrder> PurchaseOrders { get; set; } = null!;
    public DbSet<AccountReceivable> AccountReceivables { get; set; } = null!;
    public DbSet<ProfessionalLicense> ProfessionalLicenses { get; set; } = null!;
    public DbSet<AuthorizedPersonnel> AuthorizedPersonnel { get; set; } = null!;
    public DbSet<ClinicalTerminologyCode> ClinicalTerminologyCodes { get; set; } = null!;
    public DbSet<InteropMessageEnvelope> InteropMessageEnvelopes { get; set; } = null!;
    public DbSet<InteropEndpointConfiguration> InteropEndpointConfigurations { get; set; } = null!;
    public DbSet<MigrationJobRun> MigrationJobRuns { get; set; } = null!;
    public DbSet<DicomStudyReference> DicomStudyReferences { get; set; } = null!;
    public DbSet<LabOrderAttachment> LabOrderAttachments { get; set; } = null!;
    public DbSet<ImagingDicomReference> ImagingDicomReferences { get; set; } = null!;
    public DbSet<HistoricalRecordSeparation> HistoricalRecordSeparations { get; set; } = null!;
    public DbSet<OmsSafetyChecklist> OmsSafetyChecklists { get; set; } = null!;
    public DbSet<SurgeryScheduleTeamMember> SurgeryScheduleTeamMembers { get; set; } = null!;
    public DbSet<SpecialtyPackage> SpecialtyPackages { get; set; } = null!;
    public DbSet<ClinicalRiskScore> ClinicalRiskScores { get; set; } = null!;
    public DbSet<OutcomeMeasure> OutcomeMeasures { get; set; } = null!;
    public DbSet<OutcomeSeries> OutcomeSeries { get; set; } = null!;
    public DbSet<PatientNotification> PatientNotifications { get; set; } = null!;
    public DbSet<PatientTask> PatientTasks { get; set; } = null!;
    public DbSet<PatientReminder> PatientReminders { get; set; } = null!;

#pragma warning disable IL2026, IL3050 // EF Core DbContext construction is isolated to the offline PostgreSQL persistence boundary.
    public ClinicDbContext(DbContextOptions<ClinicDbContext> options, IRuntimeAccessPolicy? runtimeAccessPolicy = null, IEncryptionService? encryptionService = null)
        : base(options)
    {
        _runtimeAccessPolicy = runtimeAccessPolicy;
        _encryptionService = encryptionService;
    }
#pragma warning restore IL2026, IL3050

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        
        // El interceptor se registrará externamente en la configuración del DbContext
        // para evitar problemas de dependencia circular
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configuración de Patients
        modelBuilder.Entity<Patient>(entity =>
        {
            entity.ToTable("patients");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Id).HasColumnName("id");
            entity.Property(p => p.FirstName).HasColumnName("first_name").IsRequired().HasMaxLength(100);
            entity.Property(p => p.LastName).HasColumnName("last_name").IsRequired().HasMaxLength(100);
            entity.Property(p => p.Cedula).HasColumnName("cedula").HasMaxLength(20);
            entity.Property(p => p.DateOfBirth).HasColumnName("date_of_birth");
            entity.Property(p => p.Gender).HasColumnName("gender");
            entity.Property(p => p.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(p => p.UpdatedAt).HasColumnName("updated_at");

            // Índices
            entity.HasIndex(p => p.Cedula).IsUnique().HasDatabaseName("ix_patients_cedula");
            entity.HasIndex(p => p.CreatedAt).HasDatabaseName("ix_patients_created_at");

            // Restricción única (Cedula puede ser NULL pero si existe debe ser único)
            entity.HasIndex(p => p.Cedula)
                .HasFilter("cedula IS NOT NULL")
                .IsUnique()
                .HasDatabaseName("ix_patients_cedula_unique_where_not_null");
        });

        // Configuración de MedicalRecords
        modelBuilder.Entity<MedicalRecord>(entity =>
        {
            entity.ToTable("medical_records");
            entity.HasKey(m => m.Id);

            entity.Property(m => m.Id).HasColumnName("id");
            entity.Property(m => m.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(m => m.DoctorId).HasColumnName("doctor_id").IsRequired();
            entity.Property(m => m.Date).HasColumnName("record_date").IsRequired();
            entity.Property(m => m.DiagnosisCode).HasColumnName("diagnosis_code").HasMaxLength(10);
            entity.Property(m => m.Diagnosis).HasColumnName("diagnosis").IsRequired().HasMaxLength(500);
            entity.Property(m => m.Notes).HasColumnName("notes");
            entity.Property(m => m.Treatment).HasColumnName("treatment");
            entity.Property(m => m.Prescription).HasColumnName("prescription");
            entity.Property(m => m.DoctorName).HasColumnName("doctor_name").HasMaxLength(200);
            entity.Property(m => m.IsLocked).HasColumnName("is_locked").IsRequired().HasDefaultValue(false);
            entity.Property(m => m.LockedAtUtc).HasColumnName("locked_at_utc");
            entity.Property(m => m.LockedByUserId).HasColumnName("locked_by_user_id").HasMaxLength(100);
            entity.Property(m => m.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(m => m.UpdatedAt).HasColumnName("updated_at");

            // Relación con Patient
            entity.HasOne<Patient>()
                .WithMany()
                .HasForeignKey(m => m.PatientId)
                .HasConstraintName("fk_medical_records_patient")
                .OnDelete(DeleteBehavior.Cascade);

            // Índices
            entity.HasIndex(m => m.PatientId).HasDatabaseName("ix_medical_records_patient_id");
            entity.HasIndex(m => new { m.PatientId, m.CreatedAt }).HasDatabaseName("ix_medical_records_patient_created");
            entity.HasIndex(m => m.DoctorId).HasDatabaseName("ix_medical_records_doctor_id");

            // RLS por doctor: política en capa de aplicación (RBAC); ver migraciones futuras para RLS nativo PG.
        });

        modelBuilder.Entity<ClinicalAmendment>(entity =>
        {
            entity.ToTable("clinical_amendments");
            entity.HasKey(a => a.Id);

            entity.Property(a => a.Id).HasColumnName("id");
            entity.Property(a => a.MedicalRecordId).HasColumnName("medical_record_id").IsRequired();
            entity.Property(a => a.AuthorUserId).HasColumnName("author_user_id").IsRequired();
            entity.Property(a => a.AmendedAtUtc).HasColumnName("amended_at_utc").IsRequired().HasDefaultValueSql("NOW() AT TIME ZONE 'UTC'");
            entity.Property(a => a.Reason).HasColumnName("reason").IsRequired().HasMaxLength(500);
            entity.Property(a => a.Content).HasColumnName("content").IsRequired();
            entity.Property(a => a.EvidenceHash).HasColumnName("evidence_hash").IsRequired().HasMaxLength(128);
            entity.Property(a => a.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(a => a.CreatedBy).HasColumnName("created_by");
            entity.Property(a => a.UpdatedAt).HasColumnName("updated_at");
            entity.Property(a => a.UpdatedBy).HasColumnName("updated_by");
            entity.Property(a => a.IsDeleted).HasColumnName("is_deleted").HasDefaultValue(false);
            entity.Property(a => a.DeletedAt).HasColumnName("deleted_at");

            entity.HasOne(a => a.MedicalRecord)
                .WithMany(m => m.Amendments)
                .HasForeignKey(a => a.MedicalRecordId)
                .HasConstraintName("fk_clinical_amendments_medical_record")
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(a => a.MedicalRecordId).HasDatabaseName("ix_clinical_amendments_medical_record");
            entity.HasIndex(a => a.AmendedAtUtc).HasDatabaseName("ix_clinical_amendments_amended_at");
        });

        // Configuración de Appointments
        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.ToTable("appointments");
            entity.HasKey(a => a.Id);

            entity.Property(a => a.Id).HasColumnName("id");
            entity.Property(a => a.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(a => a.DoctorId).HasColumnName("doctor_id").IsRequired();
            entity.Property(a => a.AppointmentDate).HasColumnName("appointment_date").IsRequired();
            entity.Property(a => a.DurationMinutes).HasColumnName("duration_minutes").HasDefaultValue(30);
            entity.Property(a => a.Status)
                .HasColumnName("status")
                .HasMaxLength(20)
                .HasConversion<string>()
                .IsRequired();
            entity.Property(a => a.Reason).HasColumnName("reason").HasMaxLength(500);
            entity.Property(a => a.Notes).HasColumnName("notes");
            entity.Property(a => a.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(a => a.UpdatedAt).HasColumnName("updated_at");

            // Relación con Patient
            entity.HasOne<Patient>()
                .WithMany()
                .HasForeignKey(a => a.PatientId)
                .HasConstraintName("fk_appointments_patient")
                .OnDelete(DeleteBehavior.Cascade);

            // Índices
            entity.HasIndex(a => a.PatientId).HasDatabaseName("ix_appointments_patient_id");
            entity.HasIndex(a => a.AppointmentDate).HasDatabaseName("ix_appointments_date");
            entity.HasIndex(a => new { a.DoctorId, a.AppointmentDate })
                .HasDatabaseName("ix_appointments_doctor_date");
        });

        // Configuración de PasswordHistory
        modelBuilder.Entity<PasswordHistory>(entity =>
        {
            entity.ToTable("password_history");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Id).HasColumnName("id");
            entity.Property(p => p.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(p => p.PasswordHash).HasColumnName("password_hash").IsRequired().HasMaxLength(256);
            entity.Property(p => p.ChangedAt).HasColumnName("changed_at").HasDefaultValueSql("NOW()");

            // Relación con User
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .HasConstraintName("fk_password_history_user")
                .OnDelete(DeleteBehavior.Cascade);

            // Índices
            entity.HasIndex(p => p.UserId).HasDatabaseName("ix_password_history_user_id");
            entity.HasIndex(p => new { p.UserId, p.ChangedAt })
                .HasDatabaseName("ix_password_history_user_changed")
                .IsDescending();
        });

        // Configuración de LoginAttempt
        modelBuilder.Entity<LoginAttempt>(entity =>
        {
            entity.ToTable("login_attempts");
            entity.HasKey(l => l.Id);

            entity.Property(l => l.Id).HasColumnName("id");
            entity.Property(l => l.Username).HasColumnName("username").IsRequired().HasMaxLength(100);
            entity.Property(l => l.MachineFingerprintHash).HasColumnName("machine_fingerprint_hash").HasMaxLength(64);
            entity.Property(l => l.AttemptAt).HasColumnName("attempt_at").HasDefaultValueSql("NOW()");
            entity.Property(l => l.IsSuccessful).HasColumnName("is_successful").IsRequired();
            entity.Property(l => l.IpAddress).HasColumnName("ip_address").HasMaxLength(45);
            entity.Property(l => l.UserAgent).HasColumnName("user_agent").HasMaxLength(1000);
            entity.Property(l => l.FailureReason).HasColumnName("failure_reason");

            // Índices
            entity.HasIndex(l => l.Username).HasDatabaseName("ix_login_attempts_username");
            entity.HasIndex(l => new { l.Username, l.AttemptAt })
                .HasDatabaseName("ix_login_attempts_username_attempt")
                .IsDescending();
            entity.HasIndex(l => l.MachineFingerprintHash).HasDatabaseName("ix_login_attempts_fingerprint");
        });

        // Configuración de SecurityQuestion
        modelBuilder.Entity<SecurityQuestion>(entity =>
        {
            entity.ToTable("security_questions");
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Id).HasColumnName("id");
            entity.Property(s => s.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(s => s.QuestionIndex).HasColumnName("question_index").IsRequired();
            entity.Property(s => s.QuestionText).HasColumnName("question_text").IsRequired().HasMaxLength(500);
            entity.Property(s => s.AnswerHash).HasColumnName("answer_hash").IsRequired().HasMaxLength(256);
            entity.Property(s => s.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");

            // Relación con User
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(s => s.UserId)
                .HasConstraintName("fk_security_questions_user")
                .OnDelete(DeleteBehavior.Cascade);

            // Índices
            entity.HasIndex(s => s.UserId).HasDatabaseName("ix_security_questions_user_id");
            entity.HasIndex(s => new { s.UserId, s.QuestionIndex })
                .HasDatabaseName("ix_security_questions_user_question")
                .IsUnique();

            // Restricción CHECK para question_index entre 1 y 3
            entity.HasData(
                // La restricción CHECK se agregará en la migración
            );
        });

        // Configuración de Role
        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("roles");
            entity.HasKey(r => r.Id);

            entity.Property(r => r.Id).HasColumnName("id");
            entity.Property(r => r.Code).HasColumnName("code").IsRequired().HasMaxLength(50);
            entity.Property(r => r.Name).HasColumnName("name").IsRequired().HasMaxLength(100);
            entity.Property(r => r.Description).HasColumnName("description").HasMaxLength(500);
            entity.Property(r => r.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");

            // Índices
            entity.HasIndex(r => r.Code).HasDatabaseName("ix_roles_code").IsUnique();
        });

        // Configuración de Permission
        modelBuilder.Entity<Permission>(entity =>
        {
            entity.ToTable("permissions");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Id).HasColumnName("id");
            entity.Property(p => p.Code).HasColumnName("code").IsRequired().HasMaxLength(100);
            entity.Property(p => p.Name).HasColumnName("name").IsRequired().HasMaxLength(100);
            entity.Property(p => p.Description).HasColumnName("description").HasMaxLength(500);
            entity.Property(p => p.Module).HasColumnName("module").IsRequired().HasMaxLength(50);
            entity.Property(p => p.Level).HasColumnName("level").IsRequired().HasMaxLength(20);
            entity.Property(p => p.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");

            // Índices
            entity.HasIndex(p => p.Code).HasDatabaseName("ix_permissions_code").IsUnique();
            entity.HasIndex(p => new { p.Module, p.Level }).HasDatabaseName("ix_permissions_module_level");
        });

        // Configuración de RolePermission
        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.ToTable("role_permissions");
            entity.HasKey(rp => rp.Id);

            entity.Property(rp => rp.Id).HasColumnName("id");
            entity.Property(rp => rp.RoleId).HasColumnName("role_id").IsRequired();
            entity.Property(rp => rp.PermissionId).HasColumnName("permission_id").IsRequired();
            entity.Property(rp => rp.AssignedAt).HasColumnName("assigned_at").HasDefaultValueSql("NOW()");
            entity.Property(rp => rp.AssignedBy).HasColumnName("assigned_by");

            // Relaciones
            entity.HasOne(rp => rp.Role)
                .WithMany(r => r.RolePermissions)
                .HasForeignKey(rp => rp.RoleId)
                .HasConstraintName("fk_role_permissions_role")
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(rp => rp.Permission)
                .WithMany(p => p.RolePermissions)
                .HasForeignKey(rp => rp.PermissionId)
                .HasConstraintName("fk_role_permissions_permission")
                .OnDelete(DeleteBehavior.Cascade);

            // Índices
            entity.HasIndex(rp => new { rp.RoleId, rp.PermissionId })
                .HasDatabaseName("ix_role_permissions_role_permission")
                .IsUnique();
        });

        // Configuración de UserRole
        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.ToTable("user_roles");
            entity.HasKey(ur => ur.Id);

            entity.Property(ur => ur.Id).HasColumnName("id");
            entity.Property(ur => ur.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(ur => ur.RoleId).HasColumnName("role_id").IsRequired();
            entity.Property(ur => ur.AssignedAt).HasColumnName("assigned_at").HasDefaultValueSql("NOW()");
            entity.Property(ur => ur.AssignedBy).HasColumnName("assigned_by");
            entity.Property(ur => ur.RevokedAt).HasColumnName("revoked_at");
            entity.Property(ur => ur.RevocationReason).HasColumnName("revocation_reason").HasMaxLength(500);

            // Relaciones
            entity.HasOne(ur => ur.User)
                .WithMany()
                .HasForeignKey(ur => ur.UserId)
                .HasConstraintName("fk_user_roles_user")
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(ur => ur.Role)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(ur => ur.RoleId)
                .HasConstraintName("fk_user_roles_role")
                .OnDelete(DeleteBehavior.Cascade);

            // Índices
            entity.HasIndex(ur => ur.UserId).HasDatabaseName("ix_user_roles_user_id");
            entity.HasIndex(ur => new { ur.UserId, ur.RoleId })
                .HasDatabaseName("ix_user_roles_user_role")
                .IsUnique();
            entity.HasIndex(ur => ur.RevokedAt).HasDatabaseName("ix_user_roles_revoked_at");
        });

        // Configuración de AccessLog
        modelBuilder.Entity<AccessLog>(entity =>
        {
            entity.ToTable("access_logs");
            entity.HasKey(a => a.Id);

            entity.Property(a => a.Id).HasColumnName("id");
            entity.Property(a => a.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(a => a.Resource).HasColumnName("resource").IsRequired().HasMaxLength(200);
            entity.Property(a => a.Action).HasColumnName("action").IsRequired().HasMaxLength(50);
            entity.Property(a => a.Granted).HasColumnName("granted").IsRequired();
            entity.Property(a => a.DenialReason).HasColumnName("denial_reason").HasMaxLength(500);
            entity.Property(a => a.IpAddress).HasColumnName("ip_address").HasMaxLength(45);
            entity.Property(a => a.UserAgent).HasColumnName("user_agent").HasMaxLength(1000);
            entity.Property(a => a.AttemptAt).HasColumnName("attempt_at").HasDefaultValueSql("NOW()");

            // Relación con User
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .HasConstraintName("fk_access_logs_user")
                .OnDelete(DeleteBehavior.Cascade);

            // Índices
            entity.HasIndex(a => a.UserId).HasDatabaseName("ix_access_logs_user_id");
            entity.HasIndex(a => a.Granted).HasDatabaseName("ix_access_logs_granted");
            entity.HasIndex(a => new { a.UserId, a.AttemptAt })
                .HasDatabaseName("ix_access_logs_user_attempt")
                .IsDescending();
            entity.HasIndex(a => new { a.Granted, a.AttemptAt })
                .HasDatabaseName("ix_access_logs_granted_attempt")
                .IsDescending();
        });

        // Configuración de UserSession
        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.ToTable("user_sessions");
            entity.HasKey(u => u.Id);

            entity.Property(u => u.Id).HasColumnName("id");
            entity.Property(u => u.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(u => u.MachineFingerprintHash).HasColumnName("machine_fingerprint_hash").IsRequired().HasMaxLength(64);
            entity.Property(u => u.SessionToken).HasColumnName("session_token").IsRequired().HasMaxLength(512);
            entity.Property(u => u.LoginAtUtc).HasColumnName("login_at_utc").IsRequired().HasDefaultValueSql("NOW()");
            entity.Property(u => u.LastActivityAtUtc).HasColumnName("last_activity_at_utc").IsRequired().HasDefaultValueSql("NOW()");
            entity.Property(u => u.LogoutAtUtc).HasColumnName("logout_at_utc");
            entity.Property(u => u.IsActive).HasColumnName("is_active").IsRequired().HasDefaultValueSql("true");
            entity.Property(u => u.LogoutReason).HasColumnName("logout_reason").HasMaxLength(100);
            entity.Property(u => u.IpAddress).HasColumnName("ip_address").HasMaxLength(45);
            entity.Property(u => u.UserAgent).HasColumnName("user_agent").HasMaxLength(1000);

            // Relación con User
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(u => u.UserId)
                .HasConstraintName("fk_user_sessions_user")
                .OnDelete(DeleteBehavior.Cascade);

            // Índices
            entity.HasIndex(u => u.MachineFingerprintHash).HasDatabaseName("ix_user_sessions_fingerprint");
            entity.HasIndex(u => u.IsActive).HasDatabaseName("ix_user_sessions_is_active");
            entity.HasIndex(u => u.SessionToken).HasDatabaseName("ix_user_sessions_token").IsUnique();
            entity.HasIndex(u => new { u.UserId, u.IsActive }).HasDatabaseName("ix_user_sessions_user_active");
            entity.HasIndex(u => new { u.UserId, u.MachineFingerprintHash, u.IsActive })
                .HasDatabaseName("ix_user_sessions_user_fingerprint_active");

            // Restricción CHECK para logout_at_utc
            // La restricción CHECK se agregará en la migración
        });

        // Configuración de AdminRegistration
        modelBuilder.Entity<AdminRegistration>(entity =>
        {
            entity.ToTable("admin_registrations");
            entity.HasKey(a => a.Id);

            entity.Property(a => a.Id).HasColumnName("id");
            entity.Property(a => a.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(a => a.MembershipLevel).HasColumnName("membership_level").IsRequired();
            entity.Property(a => a.MaxHwidLimit).HasColumnName("max_hwid_limit").IsRequired();
            entity.Property(a => a.OrganizationName).HasColumnName("organization_name").IsRequired().HasMaxLength(256);
            entity.Property(a => a.ContactEmail).HasColumnName("contact_email").IsRequired().HasMaxLength(256);
            entity.Property(a => a.PlanStartDate).HasColumnName("plan_start_date").IsRequired().HasDefaultValueSql("NOW()");
            entity.Property(a => a.PlanEndDate).HasColumnName("plan_end_date");
            entity.Property(a => a.IsActive).HasColumnName("is_active").IsRequired().HasDefaultValueSql("true");
            entity.Property(a => a.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(a => a.UpdatedAt).HasColumnName("updated_at");

            // Relación con User
            entity.HasOne<User>()
                .WithOne()
                .HasForeignKey<AdminRegistration>(a => a.UserId)
                .HasConstraintName("fk_admin_registrations_user")
                .OnDelete(DeleteBehavior.Cascade);

            // Índices
            entity.HasIndex(a => a.UserId).HasDatabaseName("ix_admin_registrations_user_id").IsUnique();
            entity.HasIndex(a => a.MembershipLevel).HasDatabaseName("ix_admin_registrations_membership_level");
            entity.HasIndex(a => a.IsActive).HasDatabaseName("ix_admin_registrations_is_active");
        });

        // Configuración de OrganizationSettings
        modelBuilder.Entity<OrganizationSettings>(entity =>
        {
            entity.ToTable("organization_settings");
            entity.HasKey(o => o.Id);

            entity.Property(o => o.Id).HasColumnName("id");
            entity.Property(o => o.CommercialName).HasColumnName("commercial_name").IsRequired().HasMaxLength(256);
            entity.Property(o => o.LegalName).HasColumnName("legal_name").IsRequired().HasMaxLength(256);
            entity.Property(o => o.TaxId).HasColumnName("tax_id").IsRequired().HasMaxLength(50);
            entity.Property(o => o.Address).HasColumnName("address").IsRequired().HasMaxLength(500);
            entity.Property(o => o.Phone).HasColumnName("phone").IsRequired().HasMaxLength(50);
            entity.Property(o => o.Email).HasColumnName("email").IsRequired().HasMaxLength(256);
            entity.Property(o => o.Logo).HasColumnName("logo").HasMaxLength(2000);
            entity.Property(o => o.DefaultLanguage).HasColumnName("default_language").IsRequired().HasMaxLength(10).HasDefaultValue("es");
            entity.Property(o => o.TimeZone).HasColumnName("time_zone").IsRequired().HasMaxLength(100).HasDefaultValue("America/Mexico_City");
            entity.Property(o => o.AdminRegistrationId).HasColumnName("admin_registration_id");
            entity.Property(o => o.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(o => o.UpdatedAt).HasColumnName("updated_at");
            entity.Property(o => o.CreatedBy).HasColumnName("created_by");
            entity.Property(o => o.UpdatedBy).HasColumnName("updated_by");

            // Relación con AdminRegistration
            entity.HasOne<AdminRegistration>()
                .WithOne()
                .HasForeignKey<OrganizationSettings>(o => o.AdminRegistrationId)
                .HasConstraintName("fk_organization_settings_admin")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(o => o.AdminRegistrationId).HasDatabaseName("ix_organization_settings_admin_id").IsUnique();
        });

        // Configuración de LicenseDistribution
        modelBuilder.Entity<LicenseDistribution>(entity =>
        {
            entity.ToTable("license_distributions");
            entity.HasKey(l => l.Id);

            entity.Property(l => l.Id).HasColumnName("id");
            entity.Property(l => l.AdminRegistrationId).HasColumnName("admin_registration_id").IsRequired();
            entity.Property(l => l.HwidHash).HasColumnName("hwid_hash").IsRequired().HasMaxLength(64);
            entity.Property(l => l.DistributedAt).HasColumnName("distributed_at").IsRequired().HasDefaultValueSql("NOW()");
            entity.Property(l => l.DistributionMethod).HasColumnName("distribution_method").IsRequired().HasMaxLength(100);
            entity.Property(l => l.Notes).HasColumnName("notes");
            entity.Property(l => l.IsActive).HasColumnName("is_active").IsRequired().HasDefaultValueSql("true");
            entity.Property(l => l.ActivatedAt).HasColumnName("activated_at");
            entity.Property(l => l.RequestId).HasColumnName("request_id");
            entity.Property(l => l.RevokedAt).HasColumnName("revoked_at");
            entity.Property(l => l.RevocationReason).HasColumnName("revocation_reason").HasMaxLength(500);

            // Relación con LicenseRequest
            entity.HasOne<LicenseRequest>()
                .WithMany()
                .HasForeignKey(l => l.RequestId)
                .HasConstraintName("fk_license_distributions_request")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con AdminRegistration
            entity.HasOne<AdminRegistration>()
                .WithMany(a => a.LicenseDistributions)
                .HasForeignKey(l => l.AdminRegistrationId)
                .HasConstraintName("fk_license_distributions_admin")
                .OnDelete(DeleteBehavior.Cascade);

            // Índices
            entity.HasIndex(l => l.AdminRegistrationId).HasDatabaseName("ix_license_distributions_admin_id");
            entity.HasIndex(l => l.HwidHash).HasDatabaseName("ix_license_distributions_hwid");
            entity.HasIndex(l => l.IsActive).HasDatabaseName("ix_license_distributions_is_active");
            entity.HasIndex(l => new { l.AdminRegistrationId, l.HwidHash })
                .HasDatabaseName("ix_license_distributions_admin_hwid")
                .IsUnique();
        });

        // Configuración de LicenseRequest
        modelBuilder.Entity<LicenseRequest>(entity =>
        {
            entity.ToTable("license_requests");
            entity.HasKey(l => l.Id);

            entity.Property(l => l.Id).HasColumnName("id");
            entity.Property(l => l.AdminRegistrationId).HasColumnName("admin_registration_id").IsRequired();
            entity.Property(l => l.HwidHash).HasColumnName("hwid_hash").IsRequired().HasMaxLength(64);
            entity.Property(l => l.ClinicName).HasColumnName("clinic_name").HasMaxLength(256);
            entity.Property(l => l.ContactPhone).HasColumnName("contact_phone").HasMaxLength(50);
            entity.Property(l => l.RequestedLicenses).HasColumnName("requested_licenses").IsRequired().HasDefaultValue(1);
            entity.Property(l => l.RequesterName).HasColumnName("requester_name").IsRequired().HasMaxLength(256);
            entity.Property(l => l.RequesterEmail).HasColumnName("requester_email").IsRequired().HasMaxLength(256);
            entity.Property(l => l.IsSent).HasColumnName("is_sent").IsRequired().HasDefaultValue(false);
            entity.Property(l => l.SentAt).HasColumnName("sent_at");
            entity.Property(l => l.Status).HasColumnName("status").IsRequired();
            entity.Property(l => l.RequestedAt).HasColumnName("requested_at").IsRequired().HasDefaultValueSql("NOW()");
            entity.Property(l => l.ProcessedAt).HasColumnName("processed_at");
            entity.Property(l => l.ProcessedBy).HasColumnName("processed_by");
            entity.Property(l => l.Reason).HasColumnName("reason").HasMaxLength(500);
            entity.Property(l => l.ExpiresAt).HasColumnName("expires_at");

            // Relación con AdminRegistration
            entity.HasOne<AdminRegistration>()
                .WithMany(a => a.LicenseRequests)
                .HasForeignKey(l => l.AdminRegistrationId)
                .HasConstraintName("fk_license_requests_admin")
                .OnDelete(DeleteBehavior.Cascade);

            // Índices
            entity.HasIndex(l => l.AdminRegistrationId).HasDatabaseName("ix_license_requests_admin_id");
            entity.HasIndex(l => l.HwidHash).HasDatabaseName("ix_license_requests_hwid");
            entity.HasIndex(l => l.Status).HasDatabaseName("ix_license_requests_status");
            entity.HasIndex(l => new { l.AdminRegistrationId, l.HwidHash })
                .HasDatabaseName("ix_license_requests_admin_hwid");
            entity.HasIndex(l => new { l.Status, l.RequestedAt })
                .HasDatabaseName("ix_license_requests_status_requested")
                .IsDescending();
        });

        // Configuración de Specialty
        modelBuilder.Entity<Specialty>(entity =>
        {
            entity.ToTable("specialties");
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Id).HasColumnName("id");
            entity.Property(s => s.Code).HasColumnName("code").IsRequired().HasMaxLength(20);
            entity.Property(s => s.Name).HasColumnName("name").IsRequired().HasMaxLength(256);
            entity.Property(s => s.Description).HasColumnName("description");
            entity.Property(s => s.IsActive).HasColumnName("is_active").IsRequired().HasDefaultValueSql("true");
            entity.Property(s => s.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(s => s.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(s => s.UpdatedAt).HasColumnName("updated_at");
            entity.Property(s => s.UpdatedBy).HasColumnName("updated_by");

            // Relación con User (Creator)
            entity.HasOne(s => s.Creator)
                .WithMany(u => u.CreatedSpecialties)
                .HasForeignKey(s => s.CreatedBy)
                .HasPrincipalKey(u => u.Id)
                .HasConstraintName("fk_specialties_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne(s => s.Updater)
                .WithMany(u => u.UpdatedSpecialties)
                .HasForeignKey(s => s.UpdatedBy)
                .HasPrincipalKey(u => u.Id)
                .HasConstraintName("fk_specialties_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(s => s.Code).HasDatabaseName("ix_specialties_code").IsUnique();
            entity.HasIndex(s => s.IsActive).HasDatabaseName("ix_specialties_is_active");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasOne<Specialty>()
                .WithMany()
                .HasForeignKey(u => u.SpecialtyId)
                .HasConstraintName("fk_users_specialty")
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configuración de DoctorTitle
        modelBuilder.Entity<DoctorTitle>(entity =>
        {
            entity.ToTable("doctor_titles");
            entity.HasKey(d => d.Id);

            entity.Property(d => d.Id).HasColumnName("id");
            entity.Property(d => d.SpecialtyId).HasColumnName("specialty_id").IsRequired();
            entity.Property(d => d.Title).HasColumnName("title").IsRequired().HasMaxLength(256);
            entity.Property(d => d.Abbreviation).HasColumnName("abbreviation").HasMaxLength(20);
            entity.Property(d => d.IsPrimary).HasColumnName("is_primary").IsRequired().HasDefaultValueSql("false");
            entity.Property(d => d.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(d => d.CreatedBy).HasColumnName("created_by").IsRequired();

            // Relación con Specialty
            entity.HasOne<Specialty>()
                .WithMany(s => s.DoctorTitles)
                .HasForeignKey(d => d.SpecialtyId)
                .HasConstraintName("fk_doctor_titles_specialty")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Creator)
            entity.HasOne(d => d.Creator)
                .WithMany(u => u.CreatedDoctorTitles)
                .HasForeignKey(d => d.CreatedBy)
                .HasPrincipalKey(u => u.Id)
                .HasConstraintName("fk_doctor_titles_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(d => d.SpecialtyId).HasDatabaseName("ix_doctor_titles_specialty_id");
            entity.HasIndex(d => new { d.SpecialtyId, d.Title })
                .HasDatabaseName("ix_doctor_titles_specialty_title")
                .IsUnique();
        });

        // Configuración de ProfessionalLicense
        modelBuilder.Entity<ProfessionalLicense>(entity =>
        {
            entity.ToTable("professional_licenses");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Id).HasColumnName("id");
            entity.Property(p => p.LicenseNumber).HasColumnName("license_number").IsRequired().HasMaxLength(100);
            entity.Property(p => p.IssuingAuthority).HasColumnName("issuing_authority").IsRequired().HasMaxLength(256);
            entity.Property(p => p.IssuedDate).HasColumnName("issued_date").IsRequired();
            entity.Property(p => p.ExpiryDate).HasColumnName("expiry_date");
            entity.Property(p => p.Specialty).HasColumnName("specialty").HasMaxLength(256);
            entity.Property(p => p.Status).HasColumnName("status").IsRequired();
            entity.Property(p => p.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(p => p.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(p => p.UpdatedAt).HasColumnName("updated_at");

            // Relación con User
            entity.HasOne<User>()
                .WithOne()
                .HasForeignKey<ProfessionalLicense>(p => p.UserId)
                .HasConstraintName("fk_professional_licenses_user")
                .OnDelete(DeleteBehavior.Cascade);

            // Índices
            entity.HasIndex(p => p.LicenseNumber).HasDatabaseName("ix_professional_licenses_number").IsUnique();
            entity.HasIndex(p => p.UserId).HasDatabaseName("ix_professional_licenses_user_id");
            entity.HasIndex(p => p.Status).HasDatabaseName("ix_professional_licenses_status");
        });

        // Configuración de AuthorizedPersonnel
        modelBuilder.Entity<AuthorizedPersonnel>(entity =>
        {
            entity.ToTable("authorized_personnel");
            entity.HasKey(a => a.Id);

            entity.Property(a => a.Id).HasColumnName("id");
            entity.Property(a => a.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(a => a.EmployeeNumber).HasColumnName("employee_number").IsRequired().HasMaxLength(50);
            entity.Property(a => a.Department).HasColumnName("department").HasMaxLength(256);
            entity.Property(a => a.Position).HasColumnName("position").HasMaxLength(256);
            entity.Property(a => a.HireDate).HasColumnName("hire_date").IsRequired();
            entity.Property(a => a.Status).HasColumnName("status").IsRequired();
            entity.Property(a => a.SpecialtyId).HasColumnName("specialty_id");
            entity.Property(a => a.DoctorTitleId).HasColumnName("doctor_title_id");
            entity.Property(a => a.ProfessionalLicenseId).HasColumnName("professional_license_id");
            entity.Property(a => a.Notes).HasColumnName("notes");
            entity.Property(a => a.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(a => a.UpdatedAt).HasColumnName("updated_at");

            // Relación con User
            entity.HasOne<User>()
                .WithOne()
                .HasForeignKey<AuthorizedPersonnel>(a => a.UserId)
                .HasConstraintName("fk_authorized_personnel_user")
                .OnDelete(DeleteBehavior.Cascade);

            // Relación con Specialty
            entity.HasOne<Specialty>()
                .WithMany()
                .HasForeignKey(a => a.SpecialtyId)
                .HasConstraintName("fk_authorized_personnel_specialty")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con DoctorTitle
            entity.HasOne<DoctorTitle>()
                .WithMany()
                .HasForeignKey(a => a.DoctorTitleId)
                .HasConstraintName("fk_authorized_personnel_doctor_title")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con ProfessionalLicense
            entity.HasOne<ProfessionalLicense>()
                .WithMany()
                .HasForeignKey(a => a.ProfessionalLicenseId)
                .HasConstraintName("fk_authorized_personnel_professional_license")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(a => a.UserId).HasDatabaseName("ix_authorized_personnel_user_id").IsUnique();
            entity.HasIndex(a => a.EmployeeNumber).HasDatabaseName("ix_authorized_personnel_employee_number").IsUnique();
            entity.HasIndex(a => a.Status).HasDatabaseName("ix_authorized_personnel_status");
        });

        // Configuración de ModuleConfiguration
        modelBuilder.Entity<ModuleConfiguration>(entity =>
        {
            entity.ToTable("module_configurations");
            entity.HasKey(m => m.Id);

            entity.Property(m => m.Id).HasColumnName("id");
            entity.Property(m => m.ModuleCode).HasColumnName("module_code").IsRequired().HasMaxLength(50);
            entity.Property(m => m.ModuleName).HasColumnName("module_name").IsRequired().HasMaxLength(256);
            entity.Property(m => m.Description).HasColumnName("description");
            entity.Property(m => m.SpecialtyId).HasColumnName("specialty_id");
            entity.Property(m => m.IsActive).HasColumnName("is_active").IsRequired().HasDefaultValueSql("true");
            entity.Property(m => m.AccessLevel).HasColumnName("access_level").IsRequired().HasDefaultValueSql("1");
            entity.Property(m => m.RequiredPermissions).HasColumnName("required_permissions").HasMaxLength(500);
            entity.Property(m => m.DisplayOrder).HasColumnName("display_order").IsRequired().HasDefaultValueSql("0");
            entity.Property(m => m.IconName).HasColumnName("icon_name").HasMaxLength(100);
            entity.Property(m => m.NavigationPath).HasColumnName("navigation_path").HasMaxLength(256);
            entity.Property(m => m.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(m => m.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(m => m.UpdatedAt).HasColumnName("updated_at");
            entity.Property(m => m.UpdatedBy).HasColumnName("updated_by");

            // Relación con Specialty (opcional)
            entity.HasOne<Specialty>()
                .WithMany(s => s.ConfiguredModules)
                .HasForeignKey(m => m.SpecialtyId)
                .HasConstraintName("fk_module_configurations_specialty")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(m => m.CreatedBy)
                .HasConstraintName("fk_module_configurations_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(m => m.UpdatedBy)
                .HasConstraintName("fk_module_configurations_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(m => m.ModuleCode).HasDatabaseName("ix_module_configurations_module_code").IsUnique();
            entity.HasIndex(m => m.IsActive).HasDatabaseName("ix_module_configurations_is_active");
            entity.HasIndex(m => m.SpecialtyId).HasDatabaseName("ix_module_configurations_specialty_id");
        });

        // Configuración de ReceptionRecord
        modelBuilder.Entity<ReceptionRecord>(entity =>
        {
            entity.ToTable("reception_records");
            entity.HasKey(r => r.Id);

            entity.Property(r => r.Id).HasColumnName("id");
            entity.Property(r => r.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(r => r.ArrivalTime).HasColumnName("arrival_time").IsRequired();
            entity.Property(r => r.ReasonForVisit).HasColumnName("reason_for_visit").IsRequired().HasMaxLength(500);
            entity.Property(r => r.TriageLevel).HasColumnName("triage_level").IsRequired().HasMaxLength(10);
            entity.Property(r => r.AssignedSpecialtyId).HasColumnName("assigned_specialty_id");
            entity.Property(r => r.Status).HasColumnName("status").IsRequired().HasMaxLength(50);
            entity.Property(r => r.ReceivedBy).HasColumnName("received_by").IsRequired();
            entity.Property(r => r.Notes).HasColumnName("notes");
            entity.Property(r => r.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(r => r.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(r => r.UpdatedAt).HasColumnName("updated_at");
            entity.Property(r => r.UpdatedBy).HasColumnName("updated_by");

            // Relación con Patient
            entity.HasOne<Patient>()
                .WithMany()
                .HasForeignKey(r => r.PatientId)
                .HasConstraintName("fk_reception_records_patient")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con Specialty
            entity.HasOne<Specialty>()
                .WithMany()
                .HasForeignKey(r => r.AssignedSpecialtyId)
                .HasConstraintName("fk_reception_records_specialty")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(r => r.CreatedBy)
                .HasConstraintName("fk_reception_records_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(r => r.UpdatedBy)
                .HasConstraintName("fk_reception_records_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(r => r.PatientId).HasDatabaseName("ix_reception_records_patient_id");
            entity.HasIndex(r => r.ArrivalTime).HasDatabaseName("ix_reception_records_arrival_time");
            entity.HasIndex(r => r.Status).HasDatabaseName("ix_reception_records_status");
            entity.HasIndex(r => r.TriageLevel).HasDatabaseName("ix_reception_records_triage_level");
        });

        // Configuración de InpatientAdmission
        modelBuilder.Entity<InpatientAdmission>(entity =>
        {
            entity.ToTable("inpatient_admissions");
            entity.HasKey(i => i.Id);

            entity.Property(i => i.Id).HasColumnName("id");
            entity.Property(i => i.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(i => i.AdmissionDate).HasColumnName("admission_date").IsRequired();
            entity.Property(i => i.DischargeDate).HasColumnName("discharge_date");
            entity.Property(i => i.RoomNumber).HasColumnName("room_number").IsRequired().HasMaxLength(50);
            entity.Property(i => i.BedNumber).HasColumnName("bed_number").IsRequired().HasMaxLength(50);
            entity.Property(i => i.AdmissionReason).HasColumnName("admission_reason").IsRequired().HasMaxLength(500);
            entity.Property(i => i.AttendingPhysicianId).HasColumnName("attending_physician_id").IsRequired();
            entity.Property(i => i.Status).HasColumnName("status").IsRequired().HasMaxLength(50);
            entity.Property(i => i.ProgressNotes).HasColumnName("progress_notes");
            entity.Property(i => i.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(i => i.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(i => i.UpdatedAt).HasColumnName("updated_at");
            entity.Property(i => i.UpdatedBy).HasColumnName("updated_by");

            // Relación con Patient
            entity.HasOne<Patient>()
                .WithMany()
                .HasForeignKey(i => i.PatientId)
                .HasConstraintName("fk_inpatient_admissions_patient")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Attending Physician)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(i => i.AttendingPhysicianId)
                .HasConstraintName("fk_inpatient_admissions_physician")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(i => i.CreatedBy)
                .HasConstraintName("fk_inpatient_admissions_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(i => i.UpdatedBy)
                .HasConstraintName("fk_inpatient_admissions_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(i => i.PatientId).HasDatabaseName("ix_inpatient_admissions_patient_id");
            entity.HasIndex(i => i.AdmissionDate).HasDatabaseName("ix_inpatient_admissions_admission_date");
            entity.HasIndex(i => i.Status).HasDatabaseName("ix_inpatient_admissions_status");
            entity.HasIndex(i => i.RoomNumber).HasDatabaseName("ix_inpatient_admissions_room_number");
        });

        // Configuración de ResourceAllocation
        modelBuilder.Entity<ResourceAllocation>(entity =>
        {
            entity.ToTable("resource_allocations");
            entity.HasKey(r => r.Id);

            entity.Property(r => r.Id).HasColumnName("id");
            entity.Property(r => r.AdmissionId).HasColumnName("admission_id").IsRequired();
            entity.Property(r => r.ResourceType).HasColumnName("resource_type").IsRequired().HasMaxLength(50);
            entity.Property(r => r.ResourceName).HasColumnName("resource_name").IsRequired().HasMaxLength(256);
            entity.Property(r => r.Quantity).HasColumnName("quantity").IsRequired().HasPrecision(12, 2);
            entity.Property(r => r.Unit).HasColumnName("unit").IsRequired().HasMaxLength(50);
            entity.Property(r => r.AllocatedAt).HasColumnName("allocated_at").IsRequired();
            entity.Property(r => r.AllocatedBy).HasColumnName("allocated_by").IsRequired();
            entity.Property(r => r.Notes).HasColumnName("notes");
            entity.Property(r => r.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(r => r.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(r => r.UpdatedAt).HasColumnName("updated_at");
            entity.Property(r => r.UpdatedBy).HasColumnName("updated_by");

            // Relación con InpatientAdmission
            entity.HasOne<InpatientAdmission>()
                .WithMany(i => i.ResourceAllocations)
                .HasForeignKey(r => r.AdmissionId)
                .HasConstraintName("fk_resource_allocations_admission")
                .OnDelete(DeleteBehavior.Cascade);

            // Relación con User (Allocator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(r => r.AllocatedBy)
                .HasConstraintName("fk_resource_allocations_allocator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(r => r.CreatedBy)
                .HasConstraintName("fk_resource_allocations_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(r => r.UpdatedBy)
                .HasConstraintName("fk_resource_allocations_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(r => r.AdmissionId).HasDatabaseName("ix_resource_allocations_admission_id");
            entity.HasIndex(r => r.ResourceType).HasDatabaseName("ix_resource_allocations_resource_type");
            entity.HasIndex(r => r.AllocatedAt).HasDatabaseName("ix_resource_allocations_allocated_at");
        });

        // Configuración de MedicationDosageTable
        modelBuilder.Entity<MedicationDosageTable>(entity =>
        {
            entity.ToTable("medication_dosage_tables");
            entity.HasKey(m => m.Id);

            entity.Property(m => m.Id).HasColumnName("id");
            entity.Property(m => m.MedicationName).HasColumnName("medication_name").IsRequired().HasMaxLength(256);
            entity.Property(m => m.Sex).HasColumnName("sex").IsRequired().HasMaxLength(1);
            entity.Property(m => m.WeightMinKg).HasColumnName("weight_min_kg").IsRequired().HasPrecision(8, 2);
            entity.Property(m => m.WeightMaxKg).HasColumnName("weight_max_kg").IsRequired().HasPrecision(8, 2);
            entity.Property(m => m.HeightMinCm).HasColumnName("height_min_cm").HasPrecision(8, 2);
            entity.Property(m => m.HeightMaxCm).HasColumnName("height_max_cm").HasPrecision(8, 2);
            entity.Property(m => m.BaseDose).HasColumnName("base_dose").IsRequired().HasPrecision(12, 4);
            entity.Property(m => m.DoseUnit).HasColumnName("dose_unit").IsRequired().HasMaxLength(20);
            entity.Property(m => m.CalculationType).HasColumnName("calculation_type").IsRequired().HasMaxLength(20);
            entity.Property(m => m.FrequencyHours).HasColumnName("frequency_hours").IsRequired();
            entity.Property(m => m.MaxDailyDose).HasColumnName("max_daily_dose").HasPrecision(12, 4);
            entity.Property(m => m.AdministrationNotes).HasColumnName("administration_notes");
            entity.Property(m => m.IsActive).HasColumnName("is_active").IsRequired().HasDefaultValueSql("true");
            entity.Property(m => m.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(m => m.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(m => m.UpdatedAt).HasColumnName("updated_at");
            entity.Property(m => m.UpdatedBy).HasColumnName("updated_by");

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(m => m.CreatedBy)
                .HasConstraintName("fk_medication_dosage_tables_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(m => m.UpdatedBy)
                .HasConstraintName("fk_medication_dosage_tables_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(m => m.MedicationName).HasDatabaseName("ix_medication_dosage_tables_medication_name");
            entity.HasIndex(m => m.Sex).HasDatabaseName("ix_medication_dosage_tables_sex");
            entity.HasIndex(m => new { m.WeightMinKg, m.WeightMaxKg }).HasDatabaseName("ix_medication_dosage_tables_weight_range");
        });

        // Configuración de MedicationInventory
        modelBuilder.Entity<MedicationInventory>(entity =>
        {
            entity.ToTable("medication_inventories");
            entity.HasKey(m => m.Id);

            entity.Property(m => m.Id).HasColumnName("id");
            entity.Property(m => m.MedicationCode).HasColumnName("medication_code").IsRequired().HasMaxLength(50);
            entity.Property(m => m.MedicationName).HasColumnName("medication_name").IsRequired().HasMaxLength(256);
            entity.Property(m => m.Description).HasColumnName("description");
            entity.Property(m => m.Concentration).HasColumnName("concentration").IsRequired().HasMaxLength(50);
            entity.Property(m => m.DosageForm).HasColumnName("dosage_form").IsRequired().HasMaxLength(50);
            entity.Property(m => m.CurrentStock).HasColumnName("current_stock").IsRequired();
            entity.Property(m => m.MinStock).HasColumnName("min_stock").IsRequired();
            entity.Property(m => m.MaxStock).HasColumnName("max_stock").IsRequired();
            entity.Property(m => m.Unit).HasColumnName("unit").IsRequired().HasMaxLength(20);
            entity.Property(m => m.UnitPrice).HasColumnName("unit_price").IsRequired().HasPrecision(12, 2);
            entity.Property(m => m.NextExpirationDate).HasColumnName("next_expiration_date");
            entity.Property(m => m.StorageLocation).HasColumnName("storage_location").HasMaxLength(100);
            entity.Property(m => m.RequiresRefrigeration).HasColumnName("requires_refrigeration").IsRequired().HasDefaultValueSql("false");
            entity.Property(m => m.IsActive).HasColumnName("is_active").IsRequired().HasDefaultValueSql("true");
            entity.Property(m => m.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(m => m.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(m => m.UpdatedAt).HasColumnName("updated_at");
            entity.Property(m => m.UpdatedBy).HasColumnName("updated_by");

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(m => m.CreatedBy)
                .HasConstraintName("fk_medication_inventories_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(m => m.UpdatedBy)
                .HasConstraintName("fk_medication_inventories_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(m => m.MedicationCode).HasDatabaseName("ix_medication_inventories_medication_code").IsUnique();
            entity.HasIndex(m => m.MedicationName).HasDatabaseName("ix_medication_inventories_medication_name");
            entity.HasIndex(m => m.NextExpirationDate).HasDatabaseName("ix_medication_inventories_expiration_date");
        });

        // Configuración de CashTransaction
        modelBuilder.Entity<CashTransaction>(entity =>
        {
            entity.ToTable("cash_transactions");
            entity.HasKey(c => c.Id);

            entity.Property(c => c.Id).HasColumnName("id");
            entity.Property(c => c.CashRegisterSessionId).HasColumnName("cash_register_session_id").IsRequired();
            entity.Property(c => c.TransactionType).HasColumnName("transaction_type").IsRequired().HasMaxLength(50);
            entity.Property(c => c.Amount).HasColumnName("amount").IsRequired().HasPrecision(12, 2);
            entity.Property(c => c.PaymentMethod).HasColumnName("payment_method").IsRequired().HasMaxLength(50);
            entity.Property(c => c.Reference).HasColumnName("reference").HasMaxLength(100);
            entity.Property(c => c.Description).HasColumnName("description");
            entity.Property(c => c.PatientId).HasColumnName("patient_id");
            entity.Property(c => c.PerformedBy).HasColumnName("performed_by").IsRequired();
            entity.Property(c => c.TransactionTime).HasColumnName("transaction_time").IsRequired();
            entity.Property(c => c.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(c => c.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(c => c.UpdatedAt).HasColumnName("updated_at");
            entity.Property(c => c.UpdatedBy).HasColumnName("updated_by");

            // Relación con CashRegisterSession
            entity.HasOne<CashRegisterSession>()
                .WithMany()
                .HasForeignKey(c => c.CashRegisterSessionId)
                .HasConstraintName("fk_cash_transactions_session")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con Patient
            entity.HasOne<Patient>()
                .WithMany()
                .HasForeignKey(c => c.PatientId)
                .HasConstraintName("fk_cash_transactions_patient")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Performer)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(c => c.PerformedBy)
                .HasConstraintName("fk_cash_transactions_performer")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(c => c.CreatedBy)
                .HasConstraintName("fk_cash_transactions_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(c => c.UpdatedBy)
                .HasConstraintName("fk_cash_transactions_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(c => c.CashRegisterSessionId).HasDatabaseName("ix_cash_transactions_session_id");
            entity.HasIndex(c => c.TransactionTime).HasDatabaseName("ix_cash_transactions_transaction_time");
            entity.HasIndex(c => c.TransactionType).HasDatabaseName("ix_cash_transactions_transaction_type");
        });

        // Configuración de LabTest
        modelBuilder.Entity<LabTest>(entity =>
        {
            entity.ToTable("lab_tests");
            entity.HasKey(l => l.Id);

            entity.Property(l => l.Id).HasColumnName("id");
            entity.Property(l => l.TestCode).HasColumnName("test_code").IsRequired().HasMaxLength(50);
            entity.Property(l => l.TestName).HasColumnName("test_name").IsRequired().HasMaxLength(256);
            entity.Property(l => l.Description).HasColumnName("description");
            entity.Property(l => l.Category).HasColumnName("category").IsRequired().HasMaxLength(50);
            entity.Property(l => l.Price).HasColumnName("price").IsRequired().HasPrecision(12, 2);
            entity.Property(l => l.ProcessingTimeHours).HasColumnName("processing_time_hours").IsRequired();
            entity.Property(l => l.RequiresFasting).HasColumnName("requires_fasting").IsRequired().HasDefaultValueSql("false");
            entity.Property(l => l.PreparationInstructions).HasColumnName("preparation_instructions");
            entity.Property(l => l.IsActive).HasColumnName("is_active").IsRequired().HasDefaultValueSql("true");
            entity.Property(l => l.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(l => l.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(l => l.UpdatedAt).HasColumnName("updated_at");
            entity.Property(l => l.UpdatedBy).HasColumnName("updated_by");

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(l => l.CreatedBy)
                .HasConstraintName("fk_lab_tests_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(l => l.UpdatedBy)
                .HasConstraintName("fk_lab_tests_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(l => l.TestCode).HasDatabaseName("ix_lab_tests_test_code").IsUnique();
            entity.HasIndex(l => l.Category).HasDatabaseName("ix_lab_tests_category");
        });

        // Configuración de LabOrder
        modelBuilder.Entity<LabOrder>(entity =>
        {
            entity.ToTable("lab_orders");
            entity.HasKey(l => l.Id);

            entity.Property(l => l.Id).HasColumnName("id");
            entity.Property(l => l.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(l => l.RequestingPhysicianId).HasColumnName("requesting_physician_id").IsRequired();
            entity.Property(l => l.RequestDate).HasColumnName("request_date").IsRequired();
            entity.Property(l => l.SampleCollectionDate).HasColumnName("sample_collection_date");
            entity.Property(l => l.ResultDeliveryDate).HasColumnName("result_delivery_date");
            entity.Property(l => l.Status).HasColumnName("status").IsRequired().HasMaxLength(50);
            entity.Property(l => l.Priority).HasColumnName("priority").IsRequired().HasMaxLength(20);
            entity.Property(l => l.ClinicalDiagnosis).HasColumnName("clinical_diagnosis");
            entity.Property(l => l.Notes).HasColumnName("notes");
            entity.Property(l => l.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(l => l.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(l => l.UpdatedAt).HasColumnName("updated_at");
            entity.Property(l => l.UpdatedBy).HasColumnName("updated_by");

            // Relación con Patient
            entity.HasOne<Patient>()
                .WithMany()
                .HasForeignKey(l => l.PatientId)
                .HasConstraintName("fk_lab_orders_patient")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Requesting Physician)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(l => l.RequestingPhysicianId)
                .HasConstraintName("fk_lab_orders_physician")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(l => l.CreatedBy)
                .HasConstraintName("fk_lab_orders_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(l => l.UpdatedBy)
                .HasConstraintName("fk_lab_orders_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(l => l.PatientId).HasDatabaseName("ix_lab_orders_patient_id");
            entity.HasIndex(l => l.RequestDate).HasDatabaseName("ix_lab_orders_request_date");
            entity.HasIndex(l => l.Status).HasDatabaseName("ix_lab_orders_status");
            entity.HasIndex(l => l.Priority).HasDatabaseName("ix_lab_orders_priority");
        });

        // Configuración de LabOrderTest
        modelBuilder.Entity<LabOrderTest>(entity =>
        {
            entity.ToTable("lab_order_tests");
            entity.HasKey(l => l.Id);

            entity.Property(l => l.Id).HasColumnName("id");
            entity.Property(l => l.LabOrderId).HasColumnName("lab_order_id").IsRequired();
            entity.Property(l => l.LabTestId).HasColumnName("lab_test_id").IsRequired();
            entity.Property(l => l.AppliedPrice).HasColumnName("applied_price").IsRequired().HasPrecision(12, 2);
            entity.Property(l => l.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(l => l.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(l => l.UpdatedAt).HasColumnName("updated_at");
            entity.Property(l => l.UpdatedBy).HasColumnName("updated_by");

            // Relación con LabOrder
            entity.HasOne<LabOrder>()
                .WithMany(o => o.LabOrderTests)
                .HasForeignKey(l => l.LabOrderId)
                .HasConstraintName("fk_lab_order_tests_order")
                .OnDelete(DeleteBehavior.Cascade);

            // Relación con LabTest
            entity.HasOne<LabTest>()
                .WithMany()
                .HasForeignKey(l => l.LabTestId)
                .HasConstraintName("fk_lab_order_tests_test")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(l => l.CreatedBy)
                .HasConstraintName("fk_lab_order_tests_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(l => l.UpdatedBy)
                .HasConstraintName("fk_lab_order_tests_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(l => l.LabOrderId).HasDatabaseName("ix_lab_order_tests_order_id");
            entity.HasIndex(l => l.LabTestId).HasDatabaseName("ix_lab_order_tests_test_id");
        });

        // Configuración de LabResult
        modelBuilder.Entity<LabResult>(entity =>
        {
            entity.ToTable("lab_results");
            entity.HasKey(l => l.Id);

            entity.Property(l => l.Id).HasColumnName("id");
            entity.Property(l => l.LabOrderId).HasColumnName("lab_order_id").IsRequired();
            entity.Property(l => l.LabTestId).HasColumnName("lab_test_id").IsRequired();
            entity.Property(l => l.ParameterName).HasColumnName("parameter_name").IsRequired().HasMaxLength(256);
            entity.Property(l => l.Value).HasColumnName("value").IsRequired();
            entity.Property(l => l.Unit).HasColumnName("unit").IsRequired().HasMaxLength(50);
            entity.Property(l => l.ReferenceRange).HasColumnName("reference_range");
            entity.Property(l => l.IsAbnormal).HasColumnName("is_abnormal").IsRequired().HasDefaultValueSql("false");
            entity.Property(l => l.Notes).HasColumnName("notes");
            entity.Property(l => l.PerformedBy).HasColumnName("performed_by").IsRequired();
            entity.Property(l => l.AnalysisDate).HasColumnName("analysis_date").IsRequired();
            entity.Property(l => l.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(l => l.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(l => l.UpdatedAt).HasColumnName("updated_at");
            entity.Property(l => l.UpdatedBy).HasColumnName("updated_by");

            // Relación con LabOrder
            entity.HasOne<LabOrder>()
                .WithMany(o => o.LabResults)
                .HasForeignKey(l => l.LabOrderId)
                .HasConstraintName("fk_lab_results_order")
                .OnDelete(DeleteBehavior.Cascade);

            // Relación con LabTest
            entity.HasOne<LabTest>()
                .WithMany()
                .HasForeignKey(l => l.LabTestId)
                .HasConstraintName("fk_lab_results_test")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Performer)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(l => l.PerformedBy)
                .HasConstraintName("fk_lab_results_performer")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(l => l.CreatedBy)
                .HasConstraintName("fk_lab_results_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(l => l.UpdatedBy)
                .HasConstraintName("fk_lab_results_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(l => l.LabOrderId).HasDatabaseName("ix_lab_results_order_id");
            entity.HasIndex(l => l.LabTestId).HasDatabaseName("ix_lab_results_test_id");
            entity.HasIndex(l => l.AnalysisDate).HasDatabaseName("ix_lab_results_analysis_date");
        });

        // Configuración de ImagingStudy
        modelBuilder.Entity<ImagingStudy>(entity =>
        {
            entity.ToTable("imaging_studies");
            entity.HasKey(i => i.Id);

            entity.Property(i => i.Id).HasColumnName("id");
            entity.Property(i => i.StudyCode).HasColumnName("study_code").IsRequired().HasMaxLength(50);
            entity.Property(i => i.StudyName).HasColumnName("study_name").IsRequired().HasMaxLength(256);
            entity.Property(i => i.Description).HasColumnName("description");
            entity.Property(i => i.Modality).HasColumnName("modality").IsRequired().HasMaxLength(50);
            entity.Property(i => i.Category).HasColumnName("category").IsRequired().HasMaxLength(50);
            entity.Property(i => i.Price).HasColumnName("price").IsRequired().HasPrecision(12, 2);
            entity.Property(i => i.ProcessingTimeHours).HasColumnName("processing_time_hours").IsRequired();
            entity.Property(i => i.RequiresContrast).HasColumnName("requires_contrast").IsRequired().HasDefaultValueSql("false");
            entity.Property(i => i.PreparationInstructions).HasColumnName("preparation_instructions");
            entity.Property(i => i.IsActive).HasColumnName("is_active").IsRequired().HasDefaultValueSql("true");
            entity.Property(i => i.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(i => i.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(i => i.UpdatedAt).HasColumnName("updated_at");
            entity.Property(i => i.UpdatedBy).HasColumnName("updated_by");

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(i => i.CreatedBy)
                .HasConstraintName("fk_imaging_studies_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(i => i.UpdatedBy)
                .HasConstraintName("fk_imaging_studies_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(i => i.StudyCode).HasDatabaseName("ix_imaging_studies_study_code").IsUnique();
            entity.HasIndex(i => i.Modality).HasDatabaseName("ix_imaging_studies_modality");
        });

        // Configuración de ImagingOrder
        modelBuilder.Entity<ImagingOrder>(entity =>
        {
            entity.ToTable("imaging_orders");
            entity.HasKey(i => i.Id);

            entity.Property(i => i.Id).HasColumnName("id");
            entity.Property(i => i.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(i => i.RequestingPhysicianId).HasColumnName("requesting_physician_id").IsRequired();
            entity.Property(i => i.RequestDate).HasColumnName("request_date").IsRequired();
            entity.Property(i => i.ScheduledDate).HasColumnName("scheduled_date");
            entity.Property(i => i.StudyDate).HasColumnName("study_date");
            entity.Property(i => i.ResultDeliveryDate).HasColumnName("result_delivery_date");
            entity.Property(i => i.Status).HasColumnName("status").IsRequired().HasMaxLength(50);
            entity.Property(i => i.Priority).HasColumnName("priority").IsRequired().HasMaxLength(20);
            entity.Property(i => i.ClinicalIndication).HasColumnName("clinical_indication");
            entity.Property(i => i.Notes).HasColumnName("notes");
            entity.Property(i => i.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(i => i.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(i => i.UpdatedAt).HasColumnName("updated_at");
            entity.Property(i => i.UpdatedBy).HasColumnName("updated_by");

            // Relación con Patient
            entity.HasOne<Patient>()
                .WithMany()
                .HasForeignKey(i => i.PatientId)
                .HasConstraintName("fk_imaging_orders_patient")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Requesting Physician)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(i => i.RequestingPhysicianId)
                .HasConstraintName("fk_imaging_orders_physician")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(i => i.CreatedBy)
                .HasConstraintName("fk_imaging_orders_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(i => i.UpdatedBy)
                .HasConstraintName("fk_imaging_orders_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(i => i.PatientId).HasDatabaseName("ix_imaging_orders_patient_id");
            entity.HasIndex(i => i.RequestDate).HasDatabaseName("ix_imaging_orders_request_date");
            entity.HasIndex(i => i.Status).HasDatabaseName("ix_imaging_orders_status");
            entity.HasIndex(i => i.Priority).HasDatabaseName("ix_imaging_orders_priority");
        });

        // Configuración de ImagingOrderStudy
        modelBuilder.Entity<ImagingOrderStudy>(entity =>
        {
            entity.ToTable("imaging_order_studies");
            entity.HasKey(i => i.Id);

            entity.Property(i => i.Id).HasColumnName("id");
            entity.Property(i => i.ImagingOrderId).HasColumnName("imaging_order_id").IsRequired();
            entity.Property(i => i.ImagingStudyId).HasColumnName("imaging_study_id").IsRequired();
            entity.Property(i => i.AppliedPrice).HasColumnName("applied_price").IsRequired().HasPrecision(12, 2);
            entity.Property(i => i.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(i => i.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(i => i.UpdatedAt).HasColumnName("updated_at");
            entity.Property(i => i.UpdatedBy).HasColumnName("updated_by");

            // Relación con ImagingOrder
            entity.HasOne<ImagingOrder>()
                .WithMany(o => o.ImagingOrderStudies)
                .HasForeignKey(i => i.ImagingOrderId)
                .HasConstraintName("fk_imaging_order_studies_order")
                .OnDelete(DeleteBehavior.Cascade);

            // Relación con ImagingStudy
            entity.HasOne<ImagingStudy>()
                .WithMany()
                .HasForeignKey(i => i.ImagingStudyId)
                .HasConstraintName("fk_imaging_order_studies_study")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(i => i.CreatedBy)
                .HasConstraintName("fk_imaging_order_studies_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(i => i.UpdatedBy)
                .HasConstraintName("fk_imaging_order_studies_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(i => i.ImagingOrderId).HasDatabaseName("ix_imaging_order_studies_order_id");
            entity.HasIndex(i => i.ImagingStudyId).HasDatabaseName("ix_imaging_order_studies_study_id");
        });

        // Configuración de ImagingResult
        modelBuilder.Entity<ImagingResult>(entity =>
        {
            entity.ToTable("imaging_results");
            entity.HasKey(i => i.Id);

            entity.Property(i => i.Id).HasColumnName("id");
            entity.Property(i => i.ImagingOrderId).HasColumnName("imaging_order_id").IsRequired();
            entity.Property(i => i.ImagingStudyId).HasColumnName("imaging_study_id").IsRequired();
            entity.Property(i => i.Findings).HasColumnName("findings").IsRequired();
            entity.Property(i => i.Conclusions).HasColumnName("conclusions").IsRequired();
            entity.Property(i => i.ImageFilePath).HasColumnName("image_file_path");
            entity.Property(i => i.InterpretedBy).HasColumnName("interpreted_by").IsRequired();
            entity.Property(i => i.InterpretationDate).HasColumnName("interpretation_date").IsRequired();
            entity.Property(i => i.Notes).HasColumnName("notes");
            entity.Property(i => i.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(i => i.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(i => i.UpdatedAt).HasColumnName("updated_at");
            entity.Property(i => i.UpdatedBy).HasColumnName("updated_by");

            // Relación con ImagingOrder
            entity.HasOne<ImagingOrder>()
                .WithMany(o => o.ImagingResults)
                .HasForeignKey(i => i.ImagingOrderId)
                .HasConstraintName("fk_imaging_results_order")
                .OnDelete(DeleteBehavior.Cascade);

            // Relación con ImagingStudy
            entity.HasOne<ImagingStudy>()
                .WithMany()
                .HasForeignKey(i => i.ImagingStudyId)
                .HasConstraintName("fk_imaging_results_study")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Interpreter)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(i => i.InterpretedBy)
                .HasConstraintName("fk_imaging_results_interpreter")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(i => i.CreatedBy)
                .HasConstraintName("fk_imaging_results_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(i => i.UpdatedBy)
                .HasConstraintName("fk_imaging_results_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(i => i.ImagingOrderId).HasDatabaseName("ix_imaging_results_order_id");
            entity.HasIndex(i => i.ImagingStudyId).HasDatabaseName("ix_imaging_results_study_id");
            entity.HasIndex(i => i.InterpretationDate).HasDatabaseName("ix_imaging_results_interpretation_date");
        });

        // Configuración de Surgery
        modelBuilder.Entity<Surgery>(entity =>
        {
            entity.ToTable("surgeries");
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Id).HasColumnName("id");
            entity.Property(s => s.ProcedureCode).HasColumnName("procedure_code").IsRequired().HasMaxLength(50);
            entity.Property(s => s.ProcedureName).HasColumnName("procedure_name").IsRequired().HasMaxLength(256);
            entity.Property(s => s.Description).HasColumnName("description");
            entity.Property(s => s.Category).HasColumnName("category").IsRequired().HasMaxLength(50);
            entity.Property(s => s.EstimatedDurationMinutes).HasColumnName("estimated_duration_minutes").IsRequired();
            entity.Property(s => s.Price).HasColumnName("price").IsRequired().HasPrecision(12, 2);
            entity.Property(s => s.RequiresHospitalization).HasColumnName("requires_hospitalization").IsRequired().HasDefaultValueSql("false");
            entity.Property(s => s.AnesthesiaType).HasColumnName("anesthesia_type").IsRequired().HasMaxLength(50);
            entity.Property(s => s.PreoperativeInstructions).HasColumnName("preoperative_instructions");
            entity.Property(s => s.IsActive).HasColumnName("is_active").IsRequired().HasDefaultValueSql("true");
            entity.Property(s => s.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(s => s.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(s => s.UpdatedAt).HasColumnName("updated_at");
            entity.Property(s => s.UpdatedBy).HasColumnName("updated_by");

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(s => s.CreatedBy)
                .HasConstraintName("fk_surgeries_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(s => s.UpdatedBy)
                .HasConstraintName("fk_surgeries_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(s => s.ProcedureCode).HasDatabaseName("ix_surgeries_procedure_code").IsUnique();
            entity.HasIndex(s => s.Category).HasDatabaseName("ix_surgeries_category");
        });

        // Configuración de SurgerySchedule
        modelBuilder.Entity<SurgerySchedule>(entity =>
        {
            entity.ToTable("surgery_schedules");
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Id).HasColumnName("id");
            entity.Property(s => s.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(s => s.SurgeonId).HasColumnName("surgeon_id").IsRequired();
            entity.Property(s => s.AnesthesiologistId).HasColumnName("anesthesiologist_id");
            entity.Property(s => s.ScheduledDateTime).HasColumnName("scheduled_date_time").IsRequired();
            entity.Property(s => s.ActualStartDateTime).HasColumnName("actual_start_date_time");
            entity.Property(s => s.ActualEndDateTime).HasColumnName("actual_end_date_time");
            entity.Property(s => s.Status).HasColumnName("status").IsRequired().HasMaxLength(50);
            entity.Property(s => s.Priority).HasColumnName("priority").IsRequired().HasMaxLength(20);
            entity.Property(s => s.OperatingRoomNumber).HasColumnName("operating_room_number").IsRequired().HasMaxLength(50);
            entity.Property(s => s.PreoperativeDiagnosis).HasColumnName("preoperative_diagnosis");
            entity.Property(s => s.PreoperativeNotes).HasColumnName("preoperative_notes");
            entity.Property(s => s.IntraoperativeNotes).HasColumnName("intraoperative_notes");
            entity.Property(s => s.PostoperativeNotes).HasColumnName("postoperative_notes");
            entity.Property(s => s.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(s => s.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(s => s.UpdatedAt).HasColumnName("updated_at");
            entity.Property(s => s.UpdatedBy).HasColumnName("updated_by");

            // Relación con Patient
            entity.HasOne<Patient>()
                .WithMany()
                .HasForeignKey(s => s.PatientId)
                .HasConstraintName("fk_surgery_schedules_patient")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Surgeon)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(s => s.SurgeonId)
                .HasConstraintName("fk_surgery_schedules_surgeon")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Anesthesiologist)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(s => s.AnesthesiologistId)
                .HasConstraintName("fk_surgery_schedules_anesthesiologist")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(s => s.CreatedBy)
                .HasConstraintName("fk_surgery_schedules_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(s => s.UpdatedBy)
                .HasConstraintName("fk_surgery_schedules_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(s => s.PatientId).HasDatabaseName("ix_surgery_schedules_patient_id");
            entity.HasIndex(s => s.ScheduledDateTime).HasDatabaseName("ix_surgery_schedules_scheduled_date_time");
            entity.HasIndex(s => s.Status).HasDatabaseName("ix_surgery_schedules_status");
            entity.HasIndex(s => s.Priority).HasDatabaseName("ix_surgery_schedules_priority");
            entity.HasIndex(s => s.OperatingRoomNumber).HasDatabaseName("ix_surgery_schedules_operating_room");
        });

        // Configuración de SurgeryScheduleProcedure
        modelBuilder.Entity<SurgeryScheduleProcedure>(entity =>
        {
            entity.ToTable("surgery_schedule_procedures");
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Id).HasColumnName("id");
            entity.Property(s => s.SurgeryScheduleId).HasColumnName("surgery_schedule_id").IsRequired();
            entity.Property(s => s.SurgeryId).HasColumnName("surgery_id").IsRequired();
            entity.Property(s => s.AppliedPrice).HasColumnName("applied_price").IsRequired().HasPrecision(12, 2);
            entity.Property(s => s.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(s => s.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(s => s.UpdatedAt).HasColumnName("updated_at");
            entity.Property(s => s.UpdatedBy).HasColumnName("updated_by");

            // Relación con SurgerySchedule
            entity.HasOne<SurgerySchedule>()
                .WithMany(s => s.SurgeryScheduleProcedures)
                .HasForeignKey(s => s.SurgeryScheduleId)
                .HasConstraintName("fk_surgery_schedule_procedures_schedule")
                .OnDelete(DeleteBehavior.Cascade);

            // Relación con Surgery
            entity.HasOne<Surgery>()
                .WithMany()
                .HasForeignKey(s => s.SurgeryId)
                .HasConstraintName("fk_surgery_schedule_procedures_surgery")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(s => s.CreatedBy)
                .HasConstraintName("fk_surgery_schedule_procedures_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(s => s.UpdatedBy)
                .HasConstraintName("fk_surgery_schedule_procedures_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(s => s.SurgeryScheduleId).HasDatabaseName("ix_surgery_schedule_procedures_schedule_id");
            entity.HasIndex(s => s.SurgeryId).HasDatabaseName("ix_surgery_schedule_procedures_surgery_id");
        });

        // Configuración de EmergencyVisit
        modelBuilder.Entity<EmergencyVisit>(entity =>
        {
            entity.ToTable("emergency_visits");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(e => e.ArrivalTime).HasColumnName("arrival_time").IsRequired();
            entity.Property(e => e.TriageTime).HasColumnName("triage_time");
            entity.Property(e => e.TriageLevel).HasColumnName("triage_level").IsRequired().HasMaxLength(20);
            entity.Property(e => e.AttendingPhysicianId).HasColumnName("attending_physician_id");
            entity.Property(e => e.ConsultationStartTime).HasColumnName("consultation_start_time");
            entity.Property(e => e.ConsultationEndTime).HasColumnName("consultation_end_time");
            entity.Property(e => e.Status).HasColumnName("status").IsRequired().HasMaxLength(50);
            entity.Property(e => e.ChiefComplaint).HasColumnName("chief_complaint").IsRequired();
            entity.Property(e => e.PrimaryDiagnosis).HasColumnName("primary_diagnosis");
            entity.Property(e => e.SecondaryDiagnoses).HasColumnName("secondary_diagnoses");
            entity.Property(e => e.TreatmentAdministered).HasColumnName("treatment_administered");
            entity.Property(e => e.ProgressNotes).HasColumnName("progress_notes");
            entity.Property(e => e.Disposition).HasColumnName("disposition");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(e => e.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
            entity.Property(e => e.UpdatedBy).HasColumnName("updated_by");

            // Relación con Patient
            entity.HasOne<Patient>()
                .WithMany()
                .HasForeignKey(e => e.PatientId)
                .HasConstraintName("fk_emergency_visits_patient")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Attending Physician)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(e => e.AttendingPhysicianId)
                .HasConstraintName("fk_emergency_visits_physician")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(e => e.CreatedBy)
                .HasConstraintName("fk_emergency_visits_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(e => e.UpdatedBy)
                .HasConstraintName("fk_emergency_visits_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(e => e.PatientId).HasDatabaseName("ix_emergency_visits_patient_id");
            entity.HasIndex(e => e.ArrivalTime).HasDatabaseName("ix_emergency_visits_arrival_time");
            entity.HasIndex(e => e.Status).HasDatabaseName("ix_emergency_visits_status");
            entity.HasIndex(e => e.TriageLevel).HasDatabaseName("ix_emergency_visits_triage_level");
        });

        // Configuración de UserPreferences
        modelBuilder.Entity<UserPreferences>(entity =>
        {
            entity.ToTable("user_preferences");
            entity.HasKey(u => u.Id);

            entity.Property(u => u.Id).HasColumnName("id");
            entity.Property(u => u.UserId).HasColumnName("user_id").IsRequired();
            entity.Property(u => u.TourDisabled).HasColumnName("tour_disabled").IsRequired().HasDefaultValueSql("false");
            entity.Property(u => u.PreferredLanguage).HasColumnName("preferred_language").IsRequired().HasMaxLength(5);
            entity.Property(u => u.PreferredTheme).HasColumnName("preferred_theme").IsRequired().HasMaxLength(10);
            entity.Property(u => u.NotificationsEnabled).HasColumnName("notifications_enabled").IsRequired().HasDefaultValueSql("true");
            entity.Property(u => u.SoundsEnabled).HasColumnName("sounds_enabled").IsRequired().HasDefaultValueSql("true");
            entity.Property(u => u.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(u => u.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(u => u.UpdatedAt).HasColumnName("updated_at");
            entity.Property(u => u.UpdatedBy).HasColumnName("updated_by");

            // Relación con User
            entity.HasOne<User>()
                .WithOne()
                .HasForeignKey<UserPreferences>(u => u.UserId)
                .HasConstraintName("fk_user_preferences_user")
                .OnDelete(DeleteBehavior.Cascade);

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(u => u.CreatedBy)
                .HasConstraintName("fk_user_preferences_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(u => u.UpdatedBy)
                .HasConstraintName("fk_user_preferences_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(u => u.UserId).HasDatabaseName("ix_user_preferences_user_id").IsUnique();
        });

        // Configuración de HelpArticle
        modelBuilder.Entity<HelpArticle>(entity =>
        {
            entity.ToTable("help_articles");
            entity.HasKey(h => h.Id);

            entity.Property(h => h.Id).HasColumnName("id");
            entity.Property(h => h.Title).HasColumnName("title").IsRequired().HasMaxLength(500);
            entity.Property(h => h.Content).HasColumnName("content").IsRequired();
            entity.Property(h => h.Category).HasColumnName("category").IsRequired().HasMaxLength(50);
            entity.Property(h => h.Tags).HasColumnName("tags");
            entity.Property(h => h.DisplayOrder).HasColumnName("display_order").IsRequired();
            entity.Property(h => h.IsPublished).HasColumnName("is_published").IsRequired().HasDefaultValueSql("false");
            entity.Property(h => h.ViewCount).HasColumnName("view_count").IsRequired().HasDefaultValueSql("0");
            entity.Property(h => h.IsFeatured).HasColumnName("is_featured").IsRequired().HasDefaultValueSql("false");
            entity.Property(h => h.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(h => h.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(h => h.UpdatedAt).HasColumnName("updated_at");
            entity.Property(h => h.UpdatedBy).HasColumnName("updated_by");

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(h => h.CreatedBy)
                .HasConstraintName("fk_help_articles_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(h => h.UpdatedBy)
                .HasConstraintName("fk_help_articles_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(h => h.Category).HasDatabaseName("ix_help_articles_category");
            entity.HasIndex(h => h.IsPublished).HasDatabaseName("ix_help_articles_is_published");
            entity.HasIndex(h => h.IsFeatured).HasDatabaseName("ix_help_articles_is_featured");
        });

        // Configuración de FAQ
        modelBuilder.Entity<FAQ>(entity =>
        {
            entity.ToTable("faqs");
            entity.HasKey(f => f.Id);

            entity.Property(f => f.Id).HasColumnName("id");
            entity.Property(f => f.Question).HasColumnName("question").IsRequired();
            entity.Property(f => f.Answer).HasColumnName("answer").IsRequired();
            entity.Property(f => f.Category).HasColumnName("category").IsRequired().HasMaxLength(50);
            entity.Property(f => f.DisplayOrder).HasColumnName("display_order").IsRequired();
            entity.Property(f => f.IsActive).HasColumnName("is_active").IsRequired().HasDefaultValueSql("true");
            entity.Property(f => f.ViewCount).HasColumnName("view_count").IsRequired().HasDefaultValueSql("0");
            entity.Property(f => f.HelpArticleId).HasColumnName("help_article_id");
            entity.Property(f => f.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(f => f.CreatedBy).HasColumnName("created_by").IsRequired();
            entity.Property(f => f.UpdatedAt).HasColumnName("updated_at");
            entity.Property(f => f.UpdatedBy).HasColumnName("updated_by");

            // Relación con HelpArticle
            entity.HasOne<HelpArticle>()
                .WithMany(h => h.FAQs)
                .HasForeignKey(f => f.HelpArticleId)
                .HasConstraintName("fk_faqs_help_article")
                .OnDelete(DeleteBehavior.SetNull);

            // Relación con User (Creator)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(f => f.CreatedBy)
                .HasConstraintName("fk_faqs_creator")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con User (Updater)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(f => f.UpdatedBy)
                .HasConstraintName("fk_faqs_updater")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(f => f.Category).HasDatabaseName("ix_faqs_category");
            entity.HasIndex(f => f.IsActive).HasDatabaseName("ix_faqs_is_active");
        });

        // Configuración de BillingConcept
        modelBuilder.Entity<BillingConcept>(entity =>
        {
            entity.ToTable("billing_concepts");
            entity.HasKey(b => b.Id);

            entity.Property(b => b.Id).HasColumnName("id");
            entity.Property(b => b.Name).HasColumnName("name").IsRequired().HasMaxLength(256);
            entity.Property(b => b.BasePrice).HasColumnName("base_price").IsRequired().HasPrecision(12, 2);
            entity.Property(b => b.IsActive).HasColumnName("is_active").IsRequired().HasDefaultValueSql("true");
            entity.Property(b => b.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");

            // Índices
            entity.HasIndex(b => b.Name).HasDatabaseName("ix_billing_concepts_name").IsUnique();
        });

        // Configuración de PaymentRecord
        modelBuilder.Entity<PaymentRecord>(entity =>
        {
            entity.ToTable("payment_records");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Id).HasColumnName("id");
            entity.Property(p => p.PatientId).HasColumnName("patient_id");
            entity.Property(p => p.AppointmentId).HasColumnName("appointment_id");
            entity.Property(p => p.ConceptId).HasColumnName("concept_id").IsRequired();
            entity.Property(p => p.Amount).HasColumnName("amount").IsRequired().HasPrecision(12, 2);
            entity.Property(p => p.DiscountAmount).HasColumnName("discount_amount").HasPrecision(12, 2).HasDefaultValueSql("0");
            entity.Property(p => p.DiscountReason).HasColumnName("discount_reason");
            entity.Property(p => p.PaymentMethod).HasColumnName("payment_method").IsRequired();
            entity.Property(p => p.Folio).HasColumnName("folio").IsRequired().HasMaxLength(50);
            entity.Property(p => p.TransactionHash).HasColumnName("transaction_hash").IsRequired().HasMaxLength(64);
            entity.Property(p => p.ReceiptPdfPath).HasColumnName("receipt_pdf_path").HasMaxLength(512);
            entity.Property(p => p.CashierId).HasColumnName("cashier_id").IsRequired();
            entity.Property(p => p.PaymentDate).HasColumnName("payment_date").IsRequired().HasDefaultValueSql("NOW()");
            entity.Property(p => p.Notes).HasColumnName("notes");
            entity.Property(p => p.IsVoided).HasColumnName("is_voided").IsRequired().HasDefaultValueSql("false");
            entity.Property(p => p.VoidReason).HasColumnName("void_reason");
            entity.Property(p => p.VoidBy).HasColumnName("void_by");
            entity.Property(p => p.VoidAt).HasColumnName("void_at");

            // Relación con BillingConcept
            entity.HasOne<BillingConcept>()
                .WithMany()
                .HasForeignKey(p => p.ConceptId)
                .HasConstraintName("fk_payment_records_concept")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(p => p.PatientId).HasDatabaseName("ix_payment_records_patient");
            entity.HasIndex(p => p.Folio).HasDatabaseName("ix_payment_records_folio").IsUnique();
        });

        // Configuración de CashRegisterSession
        modelBuilder.Entity<CashRegisterSession>(entity =>
        {
            entity.ToTable("cash_register_sessions");
            entity.HasKey(c => c.Id);

            entity.Property(c => c.Id).HasColumnName("id");
            entity.Property(c => c.CashierId).HasColumnName("cashier_id").IsRequired();
            entity.Property(c => c.OpenedAt).HasColumnName("opened_at").IsRequired().HasDefaultValueSql("NOW()");
            entity.Property(c => c.ClosedAt).HasColumnName("closed_at");
            entity.Property(c => c.OpeningAmount).HasColumnName("opening_amount").IsRequired().HasPrecision(12, 2);
            entity.Property(c => c.DeclaredClosingAmount).HasColumnName("declared_closing_amount").HasPrecision(12, 2);
            entity.Property(c => c.CalculatedClosingAmount).HasColumnName("calculated_closing_amount").HasPrecision(12, 2);
            entity.Property(c => c.Status).HasColumnName("status").IsRequired();
            entity.Property(c => c.PreviousSessionId).HasColumnName("previous_session_id");

            // Relación con sesión anterior
            entity.HasOne<CashRegisterSession>()
                .WithMany()
                .HasForeignKey(c => c.PreviousSessionId)
                .HasConstraintName("fk_cash_sessions_previous")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(c => new { c.CashierId, c.Status }).HasDatabaseName("ix_cash_sessions_cashier_status");
        });

        // Configuración de WarehouseProduct
        modelBuilder.Entity<WarehouseProduct>(entity =>
        {
            entity.ToTable("warehouse_products");
            entity.HasKey(w => w.Id);

            entity.Property(w => w.Id).HasColumnName("id");
            entity.Property(w => w.SkuCode).HasColumnName("sku_code").IsRequired().HasMaxLength(50);
            entity.Property(w => w.Name).HasColumnName("name").IsRequired().HasMaxLength(256);
            entity.Property(w => w.UnitOfMeasure).HasColumnName("unit_of_measure").IsRequired().HasMaxLength(30);
            entity.Property(w => w.MinStock).HasColumnName("min_stock").IsRequired().HasDefaultValueSql("0");
            entity.Property(w => w.IsActive).HasColumnName("is_active").IsRequired().HasDefaultValueSql("true");
            entity.Property(w => w.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");

            // Índices
            entity.HasIndex(w => w.SkuCode).HasDatabaseName("ix_warehouse_sku").IsUnique();
        });

        // Configuración de ProductBatch
        modelBuilder.Entity<ProductBatch>(entity =>
        {
            entity.ToTable("product_batches");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Id).HasColumnName("id");
            entity.Property(p => p.ProductId).HasColumnName("product_id").IsRequired();
            entity.Property(p => p.BatchCode).HasColumnName("batch_code").IsRequired().HasMaxLength(100);
            entity.Property(p => p.ExpirationDate).HasColumnName("expiration_date").IsRequired();
            entity.Property(p => p.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");

            // Relación con WarehouseProduct
            entity.HasOne<WarehouseProduct>()
                .WithMany(w => w.ProductBatches)
                .HasForeignKey(p => p.ProductId)
                .HasConstraintName("fk_product_batches_product")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(p => new { p.ProductId, p.BatchCode })
                .HasDatabaseName("ix_product_batches_product_batch")
                .IsUnique();
            entity.HasIndex(p => new { p.ProductId, p.ExpirationDate })
                .HasDatabaseName("ix_stock_batches");
        });

        // Configuración de StockMovement
        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.ToTable("stock_movements");
            entity.HasKey(s => s.Id);

            entity.Property(s => s.Id).HasColumnName("id");
            entity.Property(s => s.BatchId).HasColumnName("batch_id").IsRequired();
            entity.Property(s => s.MovementType).HasColumnName("movement_type").IsRequired();
            entity.Property(s => s.Quantity).HasColumnName("quantity").IsRequired();
            entity.Property(s => s.MovementHash).HasColumnName("movement_hash").IsRequired().HasMaxLength(64);
            entity.Property(s => s.JustificationText).HasColumnName("justification_text");
            entity.Property(s => s.ReferenceDocument).HasColumnName("reference_document").HasMaxLength(100);
            entity.Property(s => s.OperatorId).HasColumnName("operator_id").IsRequired();
            entity.Property(s => s.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");

            // Relación con ProductBatch
            entity.HasOne<ProductBatch>()
                .WithMany(b => b.StockMovements)
                .HasForeignKey(s => s.BatchId)
                .HasConstraintName("fk_stock_movements_batch")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(s => new { s.BatchId, s.CreatedAt })
                .HasDatabaseName("ix_stock_chain");
        });

        // Configuración de PrescriptionDispensing
        modelBuilder.Entity<PrescriptionDispensing>(entity =>
        {
            entity.ToTable("prescription_dispensing");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Id).HasColumnName("id");
            entity.Property(p => p.MedicalRecordId).HasColumnName("medical_record_id").IsRequired();
            entity.Property(p => p.BatchId).HasColumnName("batch_id").IsRequired();
            entity.Property(p => p.QuantityDispensed).HasColumnName("quantity_dispensed").IsRequired();
            entity.Property(p => p.QuantityPrescribed).HasColumnName("quantity_prescribed").IsRequired();
            entity.Property(p => p.Status).HasColumnName("status").IsRequired();
            entity.Property(p => p.NoteToDoctor).HasColumnName("note_to_doctor");
            entity.Property(p => p.DispensedAt).HasColumnName("dispensed_at").IsRequired().HasDefaultValueSql("NOW()");
            entity.Property(p => p.PharmacistId).HasColumnName("pharmacist_id").IsRequired();
            entity.Property(p => p.BatchExpirationDate).HasColumnName("batch_expiration_date").IsRequired();

            // Relación con MedicalRecord
            entity.HasOne<MedicalRecord>()
                .WithMany()
                .HasForeignKey(p => p.MedicalRecordId)
                .HasConstraintName("fk_prescription_dispensing_medical_record")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con ProductBatch
            entity.HasOne<ProductBatch>()
                .WithMany()
                .HasForeignKey(p => p.BatchId)
                .HasConstraintName("fk_prescription_dispensing_batch")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(p => p.MedicalRecordId).HasDatabaseName("ix_prescription_dispensing_medical_record");
            entity.HasIndex(p => p.BatchId).HasDatabaseName("ix_prescription_dispensing_batch");
            entity.HasIndex(p => p.Status).HasDatabaseName("ix_prescription_dispensing_status");
        });

        // Configuración de PrintJob
        modelBuilder.Entity<PrintJob>(entity =>
        {
            entity.ToTable("print_jobs");
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Id).HasColumnName("id");
            entity.Property(p => p.DocumentType).HasColumnName("document_type").IsRequired();
            entity.Property(p => p.DocumentId).HasColumnName("document_id").IsRequired().HasMaxLength(100);
            entity.Property(p => p.DocumentHash).HasColumnName("document_hash").IsRequired().HasMaxLength(64);
            entity.Property(p => p.RequestedBy).HasColumnName("requested_by").IsRequired();
            entity.Property(p => p.RequestedAt).HasColumnName("requested_at").IsRequired().HasDefaultValueSql("NOW()");
            entity.Property(p => p.PrintedAt).HasColumnName("printed_at");
            entity.Property(p => p.Copies).HasColumnName("copies").IsRequired().HasDefaultValueSql("1");
            entity.Property(p => p.IsSuccessful).HasColumnName("is_successful").IsRequired().HasDefaultValueSql("false");
            entity.Property(p => p.PrinterName).HasColumnName("printer_name").HasMaxLength(200);
            entity.Property(p => p.SecureWatermarkToken).HasColumnName("secure_watermark_token").IsRequired().HasMaxLength(256);
            entity.Property(p => p.ErrorMessage).HasColumnName("error_message");

            // Relación con User (Requester)
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(p => p.RequestedBy)
                .HasConstraintName("fk_print_jobs_requester")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(p => p.DocumentId).HasDatabaseName("ix_print_document");
            entity.HasIndex(p => p.RequestedBy).HasDatabaseName("ix_print_audit_user");
            entity.HasIndex(p => p.SecureWatermarkToken).HasDatabaseName("ix_print_watermark").IsUnique();
        });

        modelBuilder.Entity<ClinicalAlert>(entity =>
        {
            entity.ToTable("clinical_alerts");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(e => e.AlertType).HasColumnName("alert_type").IsRequired().HasMaxLength(100);
            entity.Property(e => e.RuleId).HasColumnName("rule_id");
            entity.Property(e => e.Message).HasColumnName("message");
            entity.Property(e => e.Status).HasColumnName("status").IsRequired().HasMaxLength(50);
            entity.Property(e => e.Result).HasColumnName("result");
            entity.Property(e => e.AdditionalData).HasColumnName("additional_data");
            entity.Property(e => e.ViewedAt).HasColumnName("viewed_at");
            entity.Property(e => e.ViewedBy).HasColumnName("viewed_by");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
            entity.HasIndex(e => e.PatientId).HasDatabaseName("ix_clinical_alerts_patient_id");
            entity.HasIndex(e => e.Status).HasDatabaseName("ix_clinical_alerts_status");
        });

        modelBuilder.Entity<ClinicalRule>(entity =>
        {
            entity.ToTable("clinical_rules");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(250);
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.IsActive).HasColumnName("is_active");
            entity.HasMany(e => e.Conditions).WithOne(c => c.ClinicalRule).HasForeignKey(c => c.ClinicalRuleId);
            entity.HasMany(e => e.Actions).WithOne(a => a.ClinicalRule).HasForeignKey(a => a.ClinicalRuleId);
            entity.HasIndex(e => e.IsActive).HasDatabaseName("ix_clinical_rules_is_active");
        });

        modelBuilder.Entity<ClinicalRuleCondition>(entity =>
        {
            entity.ToTable("clinical_rule_conditions");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ClinicalRuleId).HasColumnName("clinical_rule_id").IsRequired();
            entity.Property(e => e.ConditionType).HasColumnName("condition_type").HasMaxLength(150);
            entity.Property(e => e.Parameter).HasColumnName("parameter");
            entity.Property(e => e.Comparison).HasColumnName("comparison").HasMaxLength(50);
            entity.Property(e => e.Value).HasColumnName("value");
            entity.HasIndex(e => e.ClinicalRuleId).HasDatabaseName("ix_clinical_rule_conditions_rule_id");
        });

        modelBuilder.Entity<ClinicalRuleAction>(entity =>
        {
            entity.ToTable("clinical_rule_actions");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ClinicalRuleId).HasColumnName("clinical_rule_id").IsRequired();
            entity.Property(e => e.ActionType).HasColumnName("action_type").HasMaxLength(150);
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.Payload).HasColumnName("payload");
            entity.HasIndex(e => e.ClinicalRuleId).HasDatabaseName("ix_clinical_rule_actions_rule_id");
        });

        modelBuilder.Entity<PatientAllergy>(entity =>
        {
            entity.ToTable("patient_allergies");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(e => e.Substance).HasColumnName("substance").HasMaxLength(200);
            entity.Property(e => e.Reaction).HasColumnName("reaction").HasMaxLength(200);
            entity.Property(e => e.Severity).HasColumnName("severity").HasMaxLength(100);
            entity.Property(e => e.RecordedAt).HasColumnName("recorded_at").HasDefaultValueSql("NOW()");
            entity.Property(e => e.RecordedBy).HasColumnName("recorded_by");
            entity.HasIndex(e => e.PatientId).HasDatabaseName("ix_patient_allergies_patient_id");
        });

        modelBuilder.Entity<PatientChronicCondition>(entity =>
        {
            entity.ToTable("patient_chronic_conditions");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(e => e.Diagnosis).HasColumnName("diagnosis").HasMaxLength(300);
            entity.Property(e => e.Status).HasColumnName("status").HasMaxLength(100);
            entity.Property(e => e.OnsetDate).HasColumnName("onset_date");
            entity.HasIndex(e => e.PatientId).HasDatabaseName("ix_patient_chronic_conditions_patient_id");
        });

        modelBuilder.Entity<PatientActiveProblem>(entity =>
        {
            entity.ToTable("patient_active_problems");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(e => e.Problem).HasColumnName("problem").HasMaxLength(300);
            entity.Property(e => e.Status).HasColumnName("status").HasMaxLength(100);
            entity.Property(e => e.Priority).HasColumnName("priority").HasMaxLength(100);
            entity.HasIndex(e => e.PatientId).HasDatabaseName("ix_patient_active_problems_patient_id");
        });

        modelBuilder.Entity<PatientActiveMedication>(entity =>
        {
            entity.ToTable("patient_active_medications");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(e => e.Medication).HasColumnName("medication").HasMaxLength(300);
            entity.Property(e => e.Dose).HasColumnName("dose").HasMaxLength(100);
            entity.Property(e => e.Frequency).HasColumnName("frequency").HasMaxLength(100);
            entity.Property(e => e.StartDate).HasColumnName("start_date");
            entity.Property(e => e.EndDate).HasColumnName("end_date");
            entity.HasIndex(e => e.PatientId).HasDatabaseName("ix_patient_active_medications_patient_id");
        });

        modelBuilder.Entity<PatientFamilyHistory>(entity =>
        {
            entity.ToTable("patient_family_history");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(e => e.Condition).HasColumnName("condition").HasMaxLength(300);
            entity.Property(e => e.Relationship).HasColumnName("relationship").HasMaxLength(200);
            entity.Property(e => e.Notes).HasColumnName("notes");
            entity.HasIndex(e => e.PatientId).HasDatabaseName("ix_patient_family_history_patient_id");
        });

        modelBuilder.Entity<PatientImmunization>(entity =>
        {
            entity.ToTable("patient_immunizations");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(e => e.Vaccine).HasColumnName("vaccine").HasMaxLength(200);
            entity.Property(e => e.Date).HasColumnName("date");
            entity.Property(e => e.Lot).HasColumnName("lot").HasMaxLength(100);
            entity.Property(e => e.Provider).HasColumnName("provider").HasMaxLength(200);
            entity.HasIndex(e => e.PatientId).HasDatabaseName("ix_patient_immunizations_patient_id");
        });

        modelBuilder.Entity<ClinicalTerminologyCode>(entity =>
        {
            entity.ToTable("clinical_terminology_codes");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.System).HasColumnName("system").HasConversion<string>().HasMaxLength(32);
            entity.Property(e => e.Code).HasColumnName("code").HasMaxLength(64).IsRequired();
            entity.Property(e => e.Display).HasColumnName("display").HasMaxLength(500);
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.Locale).HasColumnName("locale").HasMaxLength(16);
            entity.Property(e => e.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            entity.HasIndex(e => new { e.System, e.Code }).IsUnique().HasDatabaseName("ux_terminology_system_code");
        });

        modelBuilder.Entity<InteropMessageEnvelope>(entity =>
        {
            entity.ToTable("interop_message_envelopes");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Protocol).HasColumnName("protocol").HasMaxLength(32);
            entity.Property(e => e.MessageType).HasColumnName("message_type").HasMaxLength(128);
            entity.Property(e => e.Payload).HasColumnName("payload");
            entity.Property(e => e.CorrelationId).HasColumnName("correlation_id").HasMaxLength(128);
            entity.Property(e => e.PatientId).HasColumnName("patient_id");
            entity.Property(e => e.Direction).HasColumnName("direction").HasMaxLength(16);
            entity.Property(e => e.Status).HasColumnName("status").HasMaxLength(32);
            entity.Property(e => e.ProcessedAt).HasColumnName("processed_at");
            entity.Property(e => e.ErrorMessage).HasColumnName("error_message");
            entity.HasIndex(e => e.Status).HasDatabaseName("ix_interop_envelopes_status");
        });

        modelBuilder.Entity<InteropEndpointConfiguration>(entity =>
        {
            entity.ToTable("interop_endpoint_configurations");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Protocol).HasColumnName("protocol").HasMaxLength(32).IsRequired();
            entity.Property(e => e.EndpointUrl).HasColumnName("endpoint_url").HasMaxLength(1024);
            entity.Property(e => e.IsEnabled).HasColumnName("is_enabled").HasDefaultValue(false);
            entity.Property(e => e.ApplicationEntity).HasColumnName("application_entity").HasMaxLength(128);
            entity.Property(e => e.SettingsJson).HasColumnName("settings_json");
            entity.Property(e => e.Notes).HasColumnName("notes").HasMaxLength(512);
            entity.HasIndex(e => e.Protocol).IsUnique().HasDatabaseName("ux_interop_endpoint_protocol");
        });

        modelBuilder.Entity<MigrationJobRun>(entity =>
        {
            entity.ToTable("migration_job_runs");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SourceKind).HasColumnName("source_kind").HasMaxLength(32).IsRequired();
            entity.Property(e => e.EntityType).HasColumnName("entity_type").HasMaxLength(64).IsRequired();
            entity.Property(e => e.PerformedByUserId).HasColumnName("performed_by_user_id");
            entity.Property(e => e.MigrationProfileId).HasColumnName("migration_profile_id").HasMaxLength(128);
            entity.Property(e => e.SourceReference).HasColumnName("source_reference").HasMaxLength(512);
            entity.Property(e => e.SourceIntegrityHash).HasColumnName("source_integrity_hash").HasMaxLength(128);
            entity.Property(e => e.ArtifactStoragePath).HasColumnName("artifact_storage_path").HasMaxLength(1024);
            entity.Property(e => e.ArtifactCompressed).HasColumnName("artifact_compressed");
            entity.Property(e => e.ArtifactEncrypted).HasColumnName("artifact_encrypted");
            entity.Property(e => e.TotalRecords).HasColumnName("total_records");
            entity.Property(e => e.ImportedRecords).HasColumnName("imported_records");
            entity.Property(e => e.SkippedRecords).HasColumnName("skipped_records");
            entity.Property(e => e.FailedRecords).HasColumnName("failed_records");
            entity.Property(e => e.Success).HasColumnName("success");
            entity.Property(e => e.Status).HasColumnName("status").HasMaxLength(32);
            entity.Property(e => e.ErrorSummary).HasColumnName("error_summary");
            entity.Property(e => e.StartedAtUtc).HasColumnName("started_at_utc");
            entity.Property(e => e.CompletedAtUtc).HasColumnName("completed_at_utc");
            entity.HasIndex(e => e.StartedAtUtc).HasDatabaseName("ix_migration_job_started");
        });

        modelBuilder.Entity<DicomStudyReference>(entity =>
        {
            entity.ToTable("dicom_study_references");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ImagingOrderId).HasColumnName("imaging_order_id");
            entity.Property(e => e.PatientId).HasColumnName("patient_id");
            entity.Property(e => e.StudyInstanceUid).HasColumnName("study_instance_uid").HasMaxLength(128).IsRequired();
            entity.Property(e => e.SeriesInstanceUid).HasColumnName("series_instance_uid").HasMaxLength(128);
            entity.Property(e => e.SopInstanceUid).HasColumnName("sop_instance_uid").HasMaxLength(128);
            entity.Property(e => e.Modality).HasColumnName("modality").HasMaxLength(16);
            entity.Property(e => e.PacsEndpoint).HasColumnName("pacs_endpoint").HasMaxLength(512);
            entity.Property(e => e.AccessionNumber).HasColumnName("accession_number").HasMaxLength(64);
            entity.HasIndex(e => e.StudyInstanceUid).HasDatabaseName("ix_dicom_study_uid");
        });

        modelBuilder.Entity<LabOrderAttachment>(entity =>
        {
            entity.ToTable("lab_order_attachments");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.LabOrderId).HasColumnName("lab_order_id").IsRequired();
            entity.Property(e => e.FileName).HasColumnName("file_name").HasMaxLength(260);
            entity.Property(e => e.ContentType).HasColumnName("content_type").HasMaxLength(128);
            entity.Property(e => e.StoragePath).HasColumnName("storage_path").HasMaxLength(1024);
            entity.Property(e => e.SourceSystem).HasColumnName("source_system").HasMaxLength(64);
            entity.HasOne<LabOrder>().WithMany(o => o.Attachments).HasForeignKey(e => e.LabOrderId);
            entity.HasIndex(e => e.LabOrderId).HasDatabaseName("ix_lab_order_attachments_order_id");
        });

        modelBuilder.Entity<HistoricalRecordSeparation>(entity =>
        {
            entity.ToTable("historical_record_separations");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EntityType).HasColumnName("entity_type").HasMaxLength(64).IsRequired();
            entity.Property(e => e.EntityId).HasColumnName("entity_id").IsRequired();
            entity.Property(e => e.RecordCreatedAtUtc).HasColumnName("record_created_at_utc");
            entity.Property(e => e.SeparatedAtUtc).HasColumnName("separated_at_utc");
            entity.Property(e => e.RetentionYears).HasColumnName("retention_years");
            entity.Property(e => e.AwaitingAdministrativeDecision).HasColumnName("awaiting_admin_decision");
            entity.Property(e => e.SeparationReason).HasColumnName("separation_reason").HasMaxLength(128);
            entity.HasIndex(e => new { e.EntityType, e.EntityId }).IsUnique().HasDatabaseName("ux_historical_separation_entity");
        });

        modelBuilder.Entity<OmsSafetyChecklist>(entity =>
        {
            entity.ToTable("oms_safety_checklists");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SurgeryScheduleId).HasColumnName("surgery_schedule_id").IsRequired();
            entity.Property(e => e.Phase).HasColumnName("phase").HasMaxLength(64);
            entity.Property(e => e.CompletedBy).HasColumnName("completed_by");
            entity.Property(e => e.CompletedAtUtc).HasColumnName("completed_at_utc");
            entity.HasOne<SurgerySchedule>().WithMany().HasForeignKey(e => e.SurgeryScheduleId);
            entity.HasIndex(e => new { e.SurgeryScheduleId, e.Phase }).HasDatabaseName("ix_oms_checklist_schedule_phase");
        });

        modelBuilder.Entity<SurgeryScheduleTeamMember>(entity =>
        {
            entity.ToTable("surgery_schedule_team_members");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SurgeryScheduleId).HasColumnName("surgery_schedule_id").IsRequired();
            entity.Property(e => e.Role).HasColumnName("role").HasMaxLength(64);
            entity.Property(e => e.PersonnelId).HasColumnName("personnel_id");
            entity.HasOne<SurgerySchedule>().WithMany().HasForeignKey(e => e.SurgeryScheduleId);
            entity.HasIndex(e => new { e.SurgeryScheduleId, e.Role }).IsUnique().HasDatabaseName("ux_surgery_team_role");
        });

        modelBuilder.Entity<ImagingDicomReference>(entity =>
        {
            entity.ToTable("imaging_dicom_references");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ImagingOrderId).HasColumnName("imaging_order_id").IsRequired();
            entity.Property(e => e.ImagingResultId).HasColumnName("imaging_result_id");
            entity.Property(e => e.StudyInstanceUid).HasColumnName("study_instance_uid").HasMaxLength(128).IsRequired();
            entity.Property(e => e.SeriesInstanceUid).HasColumnName("series_instance_uid").HasMaxLength(128);
            entity.Property(e => e.Modality).HasColumnName("modality").HasMaxLength(16);
            entity.Property(e => e.PacsEndpoint).HasColumnName("pacs_endpoint").HasMaxLength(512);
            entity.HasOne<ImagingOrder>().WithMany().HasForeignKey(e => e.ImagingOrderId);
            entity.HasIndex(e => e.ImagingOrderId).HasDatabaseName("ix_imaging_dicom_references_order_id");
        });

        // Mission 06.1 - New Entities Configuration
        modelBuilder.Entity<SpecialtyPackage>(entity =>
        {
            entity.ToTable("specialty_packages");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name).HasColumnName("name").IsRequired().HasMaxLength(256);
            entity.Property(e => e.SpecialtyCode).HasColumnName("specialty_code").IsRequired().HasMaxLength(50);
            entity.Property(e => e.Version).HasColumnName("version").IsRequired().HasMaxLength(20);
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.RuntimeDefinitionJson).HasColumnName("runtime_definition_json").HasColumnType("jsonb");
            entity.Property(e => e.ClinicalTemplatesJson).HasColumnName("clinical_templates_json").HasColumnType("jsonb");
            entity.Property(e => e.ValidationRulesJson).HasColumnName("validation_rules_json").HasColumnType("jsonb");
            entity.Property(e => e.CdsRulesJson).HasColumnName("cds_rules_json").HasColumnType("jsonb");
            entity.Property(e => e.IsCertified).HasColumnName("is_certified").IsRequired().HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.HasIndex(e => e.SpecialtyCode).HasDatabaseName("ix_specialty_packages_code");
            entity.HasIndex(e => e.Version).HasDatabaseName("ix_specialty_packages_version");
        });

        modelBuilder.Entity<ClinicalRiskScore>(entity =>
        {
            entity.ToTable("clinical_risk_scores");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(e => e.RiskType).HasColumnName("risk_type").IsRequired().HasMaxLength(50);
            entity.Property(e => e.RiskLevel).HasColumnName("risk_level").IsRequired().HasMaxLength(20);
            entity.Property(e => e.Score).HasColumnName("score").IsRequired();
            entity.Property(e => e.Factors).HasColumnName("factors");
            entity.Property(e => e.CalculatedAt).HasColumnName("calculated_at").HasDefaultValueSql("NOW()");
            entity.HasIndex(e => new { e.PatientId, e.RiskType }).HasDatabaseName("ix_clinical_risk_scores_patient_type");
            entity.HasIndex(e => e.RiskLevel).HasDatabaseName("ix_clinical_risk_scores_level");
        });

        modelBuilder.Entity<PatientRiskAssessment>(entity =>
        {
            entity.ToTable("patient_risk_assessments");
            entity.HasKey(e => e.PatientId);
            entity.Property(e => e.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(e => e.CardiovascularRisk).HasColumnName("cardiovascular_risk").HasMaxLength(20);
            entity.Property(e => e.MetabolicRisk).HasColumnName("metabolic_risk").HasMaxLength(20);
            entity.Property(e => e.AbandonmentRisk).HasColumnName("abandonment_risk").HasMaxLength(20);
            entity.Property(e => e.SurgicalRisk).HasColumnName("surgical_risk").HasMaxLength(20);
            entity.Property(e => e.AssessedAt).HasColumnName("assessed_at").HasDefaultValueSql("NOW()");
            entity.Ignore(e => e.RiskFactors);
            entity.HasIndex(e => e.PatientId).HasDatabaseName("ix_patient_risk_assessments_patient");
        });

        modelBuilder.Entity<OutcomeMeasure>(entity =>
        {
            entity.ToTable("outcome_measures");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name).HasColumnName("name").IsRequired().HasMaxLength(256);
            entity.Property(e => e.Category).HasColumnName("category").IsRequired().HasMaxLength(100);
            entity.Property(e => e.Unit).HasColumnName("unit").IsRequired().HasMaxLength(50);
            entity.Property(e => e.TargetValue).HasColumnName("target_value");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.HasIndex(e => e.Category).HasDatabaseName("ix_outcome_measures_category");
        });

        modelBuilder.Entity<OutcomeSeries>(entity =>
        {
            entity.ToTable("outcome_series");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(e => e.OutcomeMeasureId).HasColumnName("outcome_measure_id").IsRequired();
            entity.Property(e => e.Value).HasColumnName("value").IsRequired();
            entity.Property(e => e.RecordedAt).HasColumnName("recorded_at").HasDefaultValueSql("NOW()");
            entity.Property(e => e.Notes).HasColumnName("notes");
            entity.Property(e => e.RecordedBy).HasColumnName("recorded_by");
            entity.HasOne<OutcomeMeasure>().WithMany().HasForeignKey(e => e.OutcomeMeasureId);
            entity.HasIndex(e => new { e.PatientId, e.OutcomeMeasureId }).HasDatabaseName("ix_outcome_series_patient_measure");
            entity.HasIndex(e => e.RecordedAt).HasDatabaseName("ix_outcome_series_recorded_at");
        });

        modelBuilder.Entity<PatientNotification>(entity =>
        {
            entity.ToTable("patient_notifications");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(e => e.Type).HasColumnName("type").IsRequired().HasMaxLength(100);
            entity.Property(e => e.Message).HasColumnName("message").IsRequired();
            entity.Property(e => e.Status).HasColumnName("status").IsRequired().HasMaxLength(50);
            entity.Property(e => e.SentAt).HasColumnName("sent_at");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.HasIndex(e => e.PatientId).HasDatabaseName("ix_patient_notifications_patient");
            entity.HasIndex(e => e.Status).HasDatabaseName("ix_patient_notifications_status");
        });

        modelBuilder.Entity<PatientTask>(entity =>
        {
            entity.ToTable("patient_tasks");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(e => e.Description).HasColumnName("description").IsRequired();
            entity.Property(e => e.DueDate).HasColumnName("due_date");
            entity.Property(e => e.Completed).HasColumnName("completed").IsRequired().HasDefaultValue(false);
            entity.Property(e => e.CompletedAt).HasColumnName("completed_at");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.HasIndex(e => e.PatientId).HasDatabaseName("ix_patient_tasks_patient");
            entity.HasIndex(e => e.Completed).HasDatabaseName("ix_patient_tasks_completed");
            entity.HasIndex(e => e.DueDate).HasDatabaseName("ix_patient_tasks_due_date");
        });

        modelBuilder.Entity<PatientReminder>(entity =>
        {
            entity.ToTable("patient_reminders");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.PatientId).HasColumnName("patient_id").IsRequired();
            entity.Property(e => e.ReminderType).HasColumnName("reminder_type").IsRequired().HasMaxLength(100);
            entity.Property(e => e.ScheduledAt).HasColumnName("scheduled_at").IsRequired();
            entity.Property(e => e.Details).HasColumnName("details");
            entity.Property(e => e.Sent).HasColumnName("sent").IsRequired().HasDefaultValue(false);
            entity.Property(e => e.SentAt).HasColumnName("sent_at");
            entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.HasIndex(e => e.PatientId).HasDatabaseName("ix_patient_reminders_patient");
            entity.HasIndex(e => e.ScheduledAt).HasDatabaseName("ix_patient_reminders_scheduled_at");
            entity.HasIndex(e => e.Sent).HasDatabaseName("ix_patient_reminders_sent");
        });

        // Configuración de ConsentRecord
        modelBuilder.Entity<ConsentRecord>(entity =>
        {
            entity.ToTable("consent_records");
            entity.HasKey(c => c.Id);

            entity.Property(c => c.Id).HasColumnName("id");
            entity.Property(c => c.SubjectId).HasColumnName("subject_id").IsRequired();
            entity.Property(c => c.SubjectType).HasColumnName("subject_type").IsRequired().HasMaxLength(50);
            entity.Property(c => c.ConsentType).HasColumnName("consent_type").IsRequired();
            entity.Property(c => c.Region).HasColumnName("region").IsRequired().HasMaxLength(10);
            entity.Property(c => c.PrivacyNoticeVersion).HasColumnName("privacy_notice_version").IsRequired().HasMaxLength(50);
            entity.Property(c => c.Version).HasColumnName("version").IsRequired().HasMaxLength(20).HasDefaultValue("1.0");
            entity.Property(c => c.AcceptedAtUtc).HasColumnName("accepted_at_utc").IsRequired();
            entity.Property(c => c.AcceptedByUserId).HasColumnName("accepted_by_user_id");
            entity.Property(c => c.EvidenceHash).HasColumnName("evidence_hash").IsRequired().HasMaxLength(256);
            entity.Property(c => c.DocumentHash).HasColumnName("document_hash").IsRequired().HasMaxLength(256);
            entity.Property(c => c.RevokedAtUtc).HasColumnName("revoked_at_utc");
            entity.Property(c => c.RevocationReason).HasColumnName("revocation_reason").HasMaxLength(500);
            entity.Property(c => c.ClinicalEncounterId).HasColumnName("clinical_encounter_id");
            entity.Property(c => c.SurgeryScheduleId).HasColumnName("surgery_schedule_id");
            entity.Property(c => c.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("NOW()");
            entity.Property(c => c.UpdatedAt).HasColumnName("updated_at");
            entity.Property(c => c.CreatedBy).HasColumnName("created_by");
            entity.Property(c => c.UpdatedBy).HasColumnName("updated_by");

            // Relación con ClinicalEncounter
            entity.HasOne<ClinicalEncounter>()
                .WithMany()
                .HasForeignKey(c => c.ClinicalEncounterId)
                .HasConstraintName("fk_consent_records_encounter")
                .OnDelete(DeleteBehavior.Restrict);

            // Relación con SurgerySchedule
            entity.HasOne<SurgerySchedule>()
                .WithMany()
                .HasForeignKey(c => c.SurgeryScheduleId)
                .HasConstraintName("fk_consent_records_surgery")
                .OnDelete(DeleteBehavior.Restrict);

            // Índices
            entity.HasIndex(c => c.SubjectId).HasDatabaseName("ix_consent_records_subject");
            entity.HasIndex(c => c.ConsentType).HasDatabaseName("ix_consent_records_type");
            entity.HasIndex(c => c.ClinicalEncounterId).HasDatabaseName("ix_consent_records_encounter");
            entity.HasIndex(c => c.SurgeryScheduleId).HasDatabaseName("ix_consent_records_surgery");
            entity.HasIndex(c => new { c.SubjectId, c.ConsentType, c.Version })
                .HasDatabaseName("ix_consent_records_subject_type_version");
        });

        ClinicDbContextCommerceComplianceConfiguration.Apply(modelBuilder);
    }

    /// <summary>
    /// Sobrescribir SaveChanges para agregar metadata automáticamente
    /// </summary>
    public override int SaveChanges()
    {
        EnforceRuntimeReadOnlyPolicy();
        EnforceClinicalImmutability();
        UpdateTimestamps();
        return base.SaveChanges();
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        EnforceRuntimeReadOnlyPolicy();
        EnforceClinicalImmutability();
        UpdateTimestamps();
        return await base.SaveChangesAsync(cancellationToken);
    }

    private void EnforceRuntimeReadOnlyPolicy()
    {
        if (_runtimeAccessPolicy?.IsReadOnly != true)
            return;

        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException($"Modo Solo Lectura activo por licencia: {_runtimeAccessPolicy.Reason}");
        }
    }

    private void EnforceClinicalImmutability()
    {
        foreach (var entry in ChangeTracker.Entries<IClosedClinicalRecord>())
        {
            if (entry.State is not (EntityState.Modified or EntityState.Deleted))
                continue;

            var originalIsLocked = entry.State == EntityState.Deleted
                ? entry.Entity.IsLocked
                : entry.Property(record => record.IsLocked).OriginalValue;

            if (originalIsLocked)
                throw new InvalidOperationException("Los registros clínicos cerrados son inmutables según NOM-024/HIPAA.");
        }
    }

    private void UpdateTimestamps()
    {
        var entries = ChangeTracker.Entries();

        foreach (var entry in entries)
        {
            if (entry.Entity is not Patient entity)
                continue;

            if (entry.State == EntityState.Added)
            {
                entity.CreatedAt = DateTime.UtcNow;
                entity.UpdatedAt = DateTime.UtcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                entity.UpdatedAt = DateTime.UtcNow;
            }
        }
    }

    private string? EncryptNullable(string? value)
    {
        if (string.IsNullOrEmpty(value) || _encryptionService is null || value.StartsWith("enc:", StringComparison.Ordinal))
            return value;

        return $"enc:{_encryptionService.Encrypt(value)}";
    }

    private string? DecryptNullable(string? value)
    {
        if (string.IsNullOrEmpty(value) || _encryptionService is null || !value.StartsWith("enc:", StringComparison.Ordinal))
            return value;

        return _encryptionService.Decrypt(value[4..]);
    }

    private string EncryptRequired(string value)
    {
        return EncryptNullable(value) ?? string.Empty;
    }

    private string DecryptRequired(string value)
    {
        return DecryptNullable(value) ?? string.Empty;
    }
}
