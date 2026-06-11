using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixCreatedByGuid : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "account_receivables",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientId = table.Column<Guid>(type: "uuid", nullable: false),
                    InvoiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric", nullable: false),
                    DueDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_account_receivables", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    entity_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    entity_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    old_values = table.Column<string>(type: "text", nullable: true),
                    new_values = table.Column<string>(type: "text", nullable: true),
                    ip_address = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    user_agent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    additional_info = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    hash = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    previous_hash = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_logs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "AuditBlockchain",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BlockNumber = table.Column<long>(type: "bigint", nullable: false),
                    PreviousBlockHash = table.Column<string>(type: "text", nullable: false),
                    CurrentBlockHash = table.Column<string>(type: "text", nullable: false),
                    BlockTimestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AuditLogIds = table.Column<string>(type: "text", nullable: false),
                    RecordCount = table.Column<int>(type: "integer", nullable: false),
                    MerkleRoot = table.Column<string>(type: "text", nullable: true),
                    DigitalSignature = table.Column<string>(type: "text", nullable: true),
                    IsVerified = table.Column<bool>(type: "boolean", nullable: false),
                    VerifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditBlockchain", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "billing_concepts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    base_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_billing_concepts", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "cash_register_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cashier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    opened_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    closed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    opening_amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    declared_closing_amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    calculated_closing_amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    previous_session_id = table.Column<Guid>(type: "uuid", nullable: true),
                    PreviousSessionId1 = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cash_register_sessions", x => x.id);
                    table.ForeignKey(
                        name: "FK_cash_register_sessions_cash_register_sessions_PreviousSessi~",
                        column: x => x.PreviousSessionId1,
                        principalTable: "cash_register_sessions",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_cash_sessions_previous",
                        column: x => x.previous_session_id,
                        principalTable: "cash_register_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "consent_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    region = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    privacy_notice_version = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    accepted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    accepted_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    evidence_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    revoked_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    revocation_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_consent_records", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "HardwareBindings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HardwareId = table.Column<string>(type: "text", nullable: false),
                    LicenseId = table.Column<Guid>(type: "uuid", nullable: false),
                    BindingDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HardwareBindings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ImmutableAuditLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ContentHash = table.Column<string>(type: "text", nullable: false),
                    PreviousHash = table.Column<string>(type: "text", nullable: true),
                    ActionType = table.Column<string>(type: "text", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UserName = table.Column<string>(type: "text", nullable: true),
                    HwidHash = table.Column<string>(type: "text", nullable: true),
                    Module = table.Column<string>(type: "text", nullable: false),
                    EntityType = table.Column<string>(type: "text", nullable: true),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: true),
                    EventData = table.Column<string>(type: "text", nullable: false),
                    IpAddress = table.Column<string>(type: "text", nullable: true),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsSuspicious = table.Column<bool>(type: "boolean", nullable: false),
                    SuspiciousReason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImmutableAuditLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Invoices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientId = table.Column<Guid>(type: "uuid", nullable: false),
                    Date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "numeric", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Invoices", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Licenses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LicenseKey = table.Column<string>(type: "text", nullable: false),
                    ExpirationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PatientId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Licenses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "login_attempts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    username = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    machine_fingerprint_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    attempt_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    is_successful = table.Column<bool>(type: "boolean", nullable: false),
                    ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    user_agent = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    failure_reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_login_attempts", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "OrderAlerts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderType = table.Column<string>(type: "text", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceModule = table.Column<string>(type: "text", nullable: false),
                    TargetModule = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Priority = table.Column<string>(type: "text", nullable: false),
                    Message = table.Column<string>(type: "text", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserName = table.Column<string>(type: "text", nullable: false),
                    AssignedToUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssignedToUserName = table.Column<string>(type: "text", nullable: true),
                    HwidHash = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AcknowledgedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AdditionalData = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderAlerts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "patients",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    first_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    last_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    date_of_birth = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    cedula = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    gender = table.Column<int>(type: "integer", nullable: true),
                    MedicalRecordNumber = table.Column<string>(type: "text", nullable: true),
                    Phone = table.Column<string>(type: "text", nullable: true),
                    Email = table.Column<string>(type: "text", nullable: true),
                    Address = table.Column<string>(type: "text", nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    IsBlocked = table.Column<bool>(type: "boolean", nullable: false),
                    BlockedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    BlockReason = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_patients", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "permissions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    module = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    level = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permissions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "PrivacyNoticeAcceptances",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    NoticeVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NoticeType = table.Column<int>(type: "integer", maxLength: 50, nullable: false),
                    ComplianceRegion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Language = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    AcceptedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IpAddress = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    UserAgent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    NoticeContentHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    AcceptanceMethod = table.Column<int>(type: "integer", maxLength: 50, nullable: false),
                    IsRevocable = table.Column<bool>(type: "boolean", nullable: false),
                    RevokedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevocationReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ContextData = table.Column<string>(type: "jsonb", nullable: true),
                    DigitalSignature = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrivacyNoticeAcceptances", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "products",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    cost = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    stock_quantity = table.Column<int>(type: "integer", nullable: false),
                    min_stock_level = table.Column<int>(type: "integer", nullable: false),
                    category = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    barcode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_products", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "purchase_orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierName = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ExpectedDeliveryDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReceivedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_orders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "sales",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    customer = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    total_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    payment_method = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "ServiceCatalogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    ServiceType = table.Column<string>(type: "text", nullable: false),
                    BasePrice = table.Column<decimal>(type: "numeric", nullable: false),
                    Currency = table.Column<string>(type: "text", nullable: false),
                    HwidHash = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    RequiresAuthorization = table.Column<bool>(type: "boolean", nullable: false),
                    Unit = table.Column<string>(type: "text", nullable: false),
                    TaxRate = table.Column<decimal>(type: "numeric", nullable: false),
                    Category = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AdditionalData = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceCatalogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    username = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    full_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: false),
                    role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    last_login = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    permissions = table.Column<string>(type: "jsonb", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "warehouse_products",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sku_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    unit_of_measure = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    min_stock = table.Column<int>(type: "integer", nullable: false, defaultValueSql: "0"),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_warehouse_products", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "payment_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: true),
                    appointment_id = table.Column<Guid>(type: "uuid", nullable: true),
                    concept_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    discount_amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false, defaultValueSql: "0"),
                    discount_reason = table.Column<string>(type: "text", nullable: true),
                    payment_method = table.Column<int>(type: "integer", nullable: false),
                    folio = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    transaction_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    receipt_pdf_path = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    cashier_id = table.Column<Guid>(type: "uuid", nullable: false),
                    payment_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    notes = table.Column<string>(type: "text", nullable: true),
                    is_voided = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    void_reason = table.Column<string>(type: "text", nullable: true),
                    void_by = table.Column<Guid>(type: "uuid", nullable: true),
                    void_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConceptId1 = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_records", x => x.id);
                    table.ForeignKey(
                        name: "FK_payment_records_billing_concepts_ConceptId1",
                        column: x => x.ConceptId1,
                        principalTable: "billing_concepts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_payment_records_concept",
                        column: x => x.concept_id,
                        principalTable: "billing_concepts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AccessAuditRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserName = table.Column<string>(type: "text", nullable: false),
                    HwidHash = table.Column<string>(type: "text", nullable: false),
                    Module = table.Column<string>(type: "text", nullable: false),
                    ViewName = table.Column<string>(type: "text", nullable: true),
                    AccessType = table.Column<string>(type: "text", nullable: false),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: true),
                    EntityType = table.Column<string>(type: "text", nullable: true),
                    AccessStartTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AccessEndTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DurationSeconds = table.Column<int>(type: "integer", nullable: true),
                    IpAddress = table.Column<string>(type: "text", nullable: true),
                    ActionsPerformed = table.Column<string>(type: "text", nullable: true),
                    AdditionalData = table.Column<string>(type: "text", nullable: true),
                    ImmutableAuditLogId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccessAuditRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AccessAuditRecords_ImmutableAuditLogs_ImmutableAuditLogId",
                        column: x => x.ImmutableAuditLogId,
                        principalTable: "ImmutableAuditLogs",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PrintAuditRecords",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserName = table.Column<string>(type: "text", nullable: false),
                    HwidHash = table.Column<string>(type: "text", nullable: false),
                    Module = table.Column<string>(type: "text", nullable: false),
                    DocumentType = table.Column<string>(type: "text", nullable: false),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: true),
                    EntityType = table.Column<string>(type: "text", nullable: true),
                    DocumentName = table.Column<string>(type: "text", nullable: false),
                    Copies = table.Column<int>(type: "integer", nullable: false),
                    PrintTimestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PrinterName = table.Column<string>(type: "text", nullable: true),
                    DocumentSizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    DocumentFormat = table.Column<string>(type: "text", nullable: true),
                    Reason = table.Column<string>(type: "text", nullable: true),
                    ImmutableAuditLogId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrintAuditRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrintAuditRecords_ImmutableAuditLogs_ImmutableAuditLogId",
                        column: x => x.ImmutableAuditLogId,
                        principalTable: "ImmutableAuditLogs",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "InvoiceItem",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InvoiceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InvoiceItem_Invoices_InvoiceId",
                        column: x => x.InvoiceId,
                        principalTable: "Invoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OrderTags",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Color = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    TagType = table.Column<string>(type: "text", nullable: false),
                    OrderAlertId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsSystemTag = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderTags", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderTags_OrderAlerts_OrderAlertId",
                        column: x => x.OrderAlertId,
                        principalTable: "OrderAlerts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OrderWorkflows",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    OrderType = table.Column<string>(type: "text", nullable: false),
                    CurrentState = table.Column<string>(type: "text", nullable: false),
                    PossibleStates = table.Column<string>(type: "text", nullable: false),
                    AllowedTransitions = table.Column<string>(type: "text", nullable: false),
                    OrderAlertId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    StateHistory = table.Column<string>(type: "text", nullable: false),
                    StartedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartedByUserName = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderWorkflows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderWorkflows_OrderAlerts_OrderAlertId",
                        column: x => x.OrderAlertId,
                        principalTable: "OrderAlerts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "arco_requests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_type = table.Column<int>(type: "integer", maxLength: 50, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    requested_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    due_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<int>(type: "integer", maxLength: 30, nullable: false),
                    processed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    resolution_notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    resolved_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    evidence_document_path = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    notification_method = table.Column<int>(type: "integer", maxLength: 50, nullable: false),
                    notification_address = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    notified_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    requested_data = table.Column<string>(type: "jsonb", nullable: true),
                    rectified_data = table.Column<string>(type: "jsonb", nullable: true),
                    opposition_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_arco_requests", x => x.id);
                    table.ForeignKey(
                        name: "FK_arco_requests_patients_patient_id",
                        column: x => x.patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "patient_consents",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    consent_type = table.Column<int>(type: "integer", maxLength: 50, nullable: false),
                    description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    status = table.Column<int>(type: "integer", maxLength: 50, nullable: false),
                    granted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    revoked_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    revocation_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    granted_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    consent_method = table.Column<int>(type: "integer", maxLength: 50, nullable: false),
                    evidence_document_path = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    document_version = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    document_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    consent_data = table.Column<string>(type: "jsonb", nullable: true),
                    is_sensitive_data = table.Column<bool>(type: "boolean", nullable: false),
                    is_minor = table.Column<bool>(type: "boolean", nullable: false),
                    guardian_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    guardian_relationship = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_patient_consents", x => x.id);
                    table.ForeignKey(
                        name: "FK_patient_consents_patients_patient_id",
                        column: x => x.patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "purchase_order_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PurchaseOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    UnitCost = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_order_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_purchase_order_items_purchase_orders_PurchaseOrderId",
                        column: x => x.PurchaseOrderId,
                        principalTable: "purchase_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "role_permissions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    permission_id = table.Column<Guid>(type: "uuid", nullable: false),
                    assigned_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    assigned_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_role_permissions", x => x.id);
                    table.ForeignKey(
                        name: "fk_role_permissions_permission",
                        column: x => x.permission_id,
                        principalTable: "permissions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_role_permissions_role",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sale_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    sale_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    total = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sale_items", x => x.id);
                    table.ForeignKey(
                        name: "fk_sale_items_sale",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ConsultorioBillings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HwidHash = table.Column<string>(type: "text", nullable: false),
                    ConsultorioName = table.Column<string>(type: "text", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderType = table.Column<string>(type: "text", nullable: false),
                    ServiceCatalogId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric", nullable: false),
                    Discount = table.Column<decimal>(type: "numeric", nullable: false),
                    Subtotal = table.Column<decimal>(type: "numeric", nullable: false),
                    Tax = table.Column<decimal>(type: "numeric", nullable: false),
                    Total = table.Column<decimal>(type: "numeric", nullable: false),
                    BillingStatus = table.Column<string>(type: "text", nullable: false),
                    PatientId = table.Column<Guid>(type: "uuid", nullable: true),
                    DoctorId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    BilledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PaidAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CashRegisterSessionId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsultorioBillings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConsultorioBillings_ServiceCatalogs_ServiceCatalogId",
                        column: x => x.ServiceCatalogId,
                        principalTable: "ServiceCatalogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "access_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    resource = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    action = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    granted = table.Column<bool>(type: "boolean", nullable: false),
                    denial_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    user_agent = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    attempt_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UserId1 = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_access_logs", x => x.id);
                    table.ForeignKey(
                        name: "FK_access_logs_users_UserId1",
                        column: x => x.UserId1,
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_access_logs_user",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "admin_registrations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    membership_level = table.Column<int>(type: "integer", nullable: false),
                    max_hwid_limit = table.Column<int>(type: "integer", nullable: false),
                    organization_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    contact_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    plan_start_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    plan_end_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UserId1 = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_admin_registrations", x => x.id);
                    table.ForeignKey(
                        name: "FK_admin_registrations_users_UserId1",
                        column: x => x.UserId1,
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_admin_registrations_user",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "appointments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    doctor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    appointment_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    duration_minutes = table.Column<int>(type: "integer", nullable: false, defaultValue: 30),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    PatientId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_appointments", x => x.id);
                    table.ForeignKey(
                        name: "FK_appointments_patients_PatientId1",
                        column: x => x.PatientId1,
                        principalTable: "patients",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_appointments_users_doctor_id",
                        column: x => x.doctor_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_appointments_patient",
                        column: x => x.patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cash_transactions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    cash_register_session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    transaction_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    payment_method = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: true),
                    performed_by = table.Column<Guid>(type: "uuid", nullable: false),
                    transaction_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CashRegisterSessionId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    PatientId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cash_transactions", x => x.id);
                    table.ForeignKey(
                        name: "FK_cash_transactions_cash_register_sessions_CashRegisterSessio~",
                        column: x => x.CashRegisterSessionId1,
                        principalTable: "cash_register_sessions",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_cash_transactions_patients_PatientId1",
                        column: x => x.PatientId1,
                        principalTable: "patients",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_cash_transactions_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_cash_transactions_patient",
                        column: x => x.patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_cash_transactions_performer",
                        column: x => x.performed_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_cash_transactions_session",
                        column: x => x.cash_register_session_id,
                        principalTable: "cash_register_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_cash_transactions_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "emergency_visits",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    arrival_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    triage_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    triage_level = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    attending_physician_id = table.Column<Guid>(type: "uuid", nullable: true),
                    consultation_start_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    consultation_end_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    chief_complaint = table.Column<string>(type: "text", nullable: false),
                    primary_diagnosis = table.Column<string>(type: "text", nullable: true),
                    secondary_diagnoses = table.Column<string>(type: "text", nullable: true),
                    treatment_administered = table.Column<string>(type: "text", nullable: true),
                    progress_notes = table.Column<string>(type: "text", nullable: true),
                    disposition = table.Column<string>(type: "text", nullable: true),
                    PatientId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_emergency_visits", x => x.id);
                    table.ForeignKey(
                        name: "FK_emergency_visits_patients_PatientId1",
                        column: x => x.PatientId1,
                        principalTable: "patients",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_emergency_visits_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_emergency_visits_patient",
                        column: x => x.patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_emergency_visits_physician",
                        column: x => x.attending_physician_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_emergency_visits_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "help_articles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    tags = table.Column<string>(type: "text", nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false),
                    is_published = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    view_count = table.Column<int>(type: "integer", nullable: false, defaultValueSql: "0"),
                    is_featured = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_help_articles", x => x.id);
                    table.ForeignKey(
                        name: "fk_help_articles_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_help_articles_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "imaging_studies",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    study_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    study_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    modality = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    processing_time_hours = table.Column<int>(type: "integer", nullable: false),
                    requires_contrast = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    preparation_instructions = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imaging_studies", x => x.id);
                    table.ForeignKey(
                        name: "fk_imaging_studies_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_imaging_studies_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "inpatient_admissions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    admission_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    discharge_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    room_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    bed_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    admission_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    attending_physician_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    progress_notes = table.Column<string>(type: "text", nullable: true),
                    PatientId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inpatient_admissions", x => x.id);
                    table.ForeignKey(
                        name: "FK_inpatient_admissions_patients_PatientId1",
                        column: x => x.PatientId1,
                        principalTable: "patients",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_inpatient_admissions_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_inpatient_admissions_patient",
                        column: x => x.patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_inpatient_admissions_physician",
                        column: x => x.attending_physician_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_inpatient_admissions_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "lab_tests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    test_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    test_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    processing_time_hours = table.Column<int>(type: "integer", nullable: false),
                    requires_fasting = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    preparation_instructions = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lab_tests", x => x.id);
                    table.ForeignKey(
                        name: "fk_lab_tests_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lab_tests_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "medical_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    doctor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    record_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    diagnosis_code = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    diagnosis = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    treatment = table.Column<string>(type: "text", nullable: true),
                    prescription = table.Column<string>(type: "text", nullable: true),
                    doctor_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    is_locked = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    locked_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    locked_by_user_id = table.Column<Guid>(type: "uuid", maxLength: 100, nullable: true),
                    PatientId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_medical_records", x => x.id);
                    table.ForeignKey(
                        name: "FK_medical_records_patients_PatientId1",
                        column: x => x.PatientId1,
                        principalTable: "patients",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_medical_records_users_doctor_id",
                        column: x => x.doctor_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_medical_records_patient",
                        column: x => x.patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "medication_dosage_tables",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    medication_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    sex = table.Column<string>(type: "character varying(1)", maxLength: 1, nullable: false),
                    weight_min_kg = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    weight_max_kg = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    height_min_cm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    height_max_cm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    base_dose = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: false),
                    dose_unit = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    calculation_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    frequency_hours = table.Column<int>(type: "integer", nullable: false),
                    max_daily_dose = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    administration_notes = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_medication_dosage_tables", x => x.id);
                    table.ForeignKey(
                        name: "fk_medication_dosage_tables_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_medication_dosage_tables_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "medication_inventories",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    medication_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    medication_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    concentration = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    dosage_form = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    current_stock = table.Column<int>(type: "integer", nullable: false),
                    min_stock = table.Column<int>(type: "integer", nullable: false),
                    max_stock = table.Column<int>(type: "integer", nullable: false),
                    unit = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    next_expiration_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    storage_location = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    requires_refrigeration = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_medication_inventories", x => x.id);
                    table.ForeignKey(
                        name: "fk_medication_inventories_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_medication_inventories_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "password_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    password_hash = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    changed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UserId1 = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_password_history", x => x.id);
                    table.ForeignKey(
                        name: "FK_password_history_users_UserId1",
                        column: x => x.UserId1,
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_password_history_user",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "print_jobs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_type = table.Column<int>(type: "integer", nullable: false),
                    document_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    document_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    requested_by = table.Column<Guid>(type: "uuid", nullable: false),
                    requested_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    printed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    copies = table.Column<int>(type: "integer", nullable: false, defaultValueSql: "1"),
                    is_successful = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    printer_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    secure_watermark_token = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    error_message = table.Column<string>(type: "text", nullable: true),
                    RequesterId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_print_jobs", x => x.id);
                    table.ForeignKey(
                        name: "FK_print_jobs_users_RequesterId",
                        column: x => x.RequesterId,
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_print_jobs_requester",
                        column: x => x.requested_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "security_questions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    question_index = table.Column<int>(type: "integer", nullable: false),
                    question_text = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    answer_hash = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    UserId1 = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_questions", x => x.id);
                    table.ForeignKey(
                        name: "FK_security_questions_users_UserId1",
                        column: x => x.UserId1,
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_security_questions_user",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "specialties",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdaterId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_specialties", x => x.id);
                    table.ForeignKey(
                        name: "FK_specialties_users_CreatorId",
                        column: x => x.CreatorId,
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_specialties_users_UpdaterId",
                        column: x => x.UpdaterId,
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_specialties_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_specialties_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "surgeries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    procedure_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    procedure_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    estimated_duration_minutes = table.Column<int>(type: "integer", nullable: false),
                    price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    requires_hospitalization = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    anesthesia_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    preoperative_instructions = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_surgeries", x => x.id);
                    table.ForeignKey(
                        name: "fk_surgeries_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgeries_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_preferences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tour_disabled = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    preferred_language = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    preferred_theme = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    notifications_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    sounds_enabled = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    UserId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_preferences", x => x.id);
                    table.ForeignKey(
                        name: "FK_user_preferences_users_UserId1",
                        column: x => x.UserId1,
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_user_preferences_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_user_preferences_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_user_preferences_user",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_roles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    assigned_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    assigned_by = table.Column<Guid>(type: "uuid", nullable: true),
                    revoked_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    revocation_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_roles", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_roles_role",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_roles_user",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    machine_fingerprint_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    session_token = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    login_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    last_activity_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    logout_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    logout_reason = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    user_agent = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    UserId1 = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_sessions", x => x.id);
                    table.ForeignKey(
                        name: "FK_user_sessions_users_UserId1",
                        column: x => x.UserId1,
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_user_sessions_user",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "product_batches",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    batch_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    expiration_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    ProductId1 = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_batches", x => x.id);
                    table.ForeignKey(
                        name: "FK_product_batches_warehouse_products_ProductId1",
                        column: x => x.ProductId1,
                        principalTable: "warehouse_products",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_product_batches_product",
                        column: x => x.product_id,
                        principalTable: "warehouse_products",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "license_requests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    admin_registration_id = table.Column<Guid>(type: "uuid", nullable: false),
                    hwid_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Source = table.Column<int>(type: "integer", nullable: false),
                    ComputerName = table.Column<string>(type: "text", nullable: true),
                    NetworkAddress = table.Column<string>(type: "text", nullable: true),
                    clinic_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    contact_phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    requested_licenses = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    requester_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    requester_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    IncludeInBatch = table.Column<bool>(type: "boolean", nullable: false),
                    KeyGeneratedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    KeySentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ActivatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    GeneratedKeyFileName = table.Column<string>(type: "text", nullable: true),
                    requested_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    processed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    processed_by = table.Column<Guid>(type: "uuid", nullable: true),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_sent = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    sent_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AdminRegistrationId1 = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_license_requests", x => x.id);
                    table.ForeignKey(
                        name: "FK_license_requests_admin_registrations_AdminRegistrationId1",
                        column: x => x.AdminRegistrationId1,
                        principalTable: "admin_registrations",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_license_requests_admin",
                        column: x => x.admin_registration_id,
                        principalTable: "admin_registrations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "faqs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    question = table.Column<string>(type: "text", nullable: false),
                    answer = table.Column<string>(type: "text", nullable: false),
                    category = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    view_count = table.Column<int>(type: "integer", nullable: false, defaultValueSql: "0"),
                    help_article_id = table.Column<Guid>(type: "uuid", nullable: true),
                    HelpArticleId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_faqs", x => x.id);
                    table.ForeignKey(
                        name: "FK_faqs_help_articles_HelpArticleId1",
                        column: x => x.HelpArticleId1,
                        principalTable: "help_articles",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_faqs_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_faqs_help_article",
                        column: x => x.help_article_id,
                        principalTable: "help_articles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_faqs_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "imaging_orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    requesting_physician_id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    scheduled_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    study_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    result_delivery_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    priority = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    clinical_indication = table.Column<string>(type: "text", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    PatientId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    ImagingStudyId = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imaging_orders", x => x.id);
                    table.ForeignKey(
                        name: "FK_imaging_orders_imaging_studies_ImagingStudyId",
                        column: x => x.ImagingStudyId,
                        principalTable: "imaging_studies",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_imaging_orders_patients_PatientId1",
                        column: x => x.PatientId1,
                        principalTable: "patients",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_imaging_orders_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_imaging_orders_patient",
                        column: x => x.patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_imaging_orders_physician",
                        column: x => x.requesting_physician_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_imaging_orders_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "resource_allocations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    admission_id = table.Column<Guid>(type: "uuid", nullable: false),
                    resource_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    resource_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    unit = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    allocated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    allocated_by = table.Column<Guid>(type: "uuid", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    AdmissionId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_resource_allocations", x => x.id);
                    table.ForeignKey(
                        name: "FK_resource_allocations_inpatient_admissions_AdmissionId1",
                        column: x => x.AdmissionId1,
                        principalTable: "inpatient_admissions",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_resource_allocations_admission",
                        column: x => x.admission_id,
                        principalTable: "inpatient_admissions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_resource_allocations_allocator",
                        column: x => x.allocated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_resource_allocations_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_resource_allocations_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "lab_orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    requesting_physician_id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    sample_collection_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    result_delivery_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    priority = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    clinical_diagnosis = table.Column<string>(type: "text", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    PatientId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    LabTestId = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lab_orders", x => x.id);
                    table.ForeignKey(
                        name: "FK_lab_orders_lab_tests_LabTestId",
                        column: x => x.LabTestId,
                        principalTable: "lab_tests",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_lab_orders_patients_PatientId1",
                        column: x => x.PatientId1,
                        principalTable: "patients",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_lab_orders_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lab_orders_patient",
                        column: x => x.patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lab_orders_physician",
                        column: x => x.requesting_physician_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lab_orders_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "clinical_amendments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    medical_record_id = table.Column<Guid>(type: "uuid", nullable: false),
                    author_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    amended_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW() AT TIME ZONE 'UTC'"),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    evidence_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_clinical_amendments", x => x.id);
                    table.ForeignKey(
                        name: "fk_clinical_amendments_medical_record",
                        column: x => x.medical_record_id,
                        principalTable: "medical_records",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "doctor_titles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    specialty_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    abbreviation = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    is_primary = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    SpecialtyId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatorId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_doctor_titles", x => x.id);
                    table.ForeignKey(
                        name: "FK_doctor_titles_specialties_SpecialtyId1",
                        column: x => x.SpecialtyId1,
                        principalTable: "specialties",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_doctor_titles_users_CreatorId",
                        column: x => x.CreatorId,
                        principalTable: "users",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_doctor_titles_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_doctor_titles_specialty",
                        column: x => x.specialty_id,
                        principalTable: "specialties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "module_configurations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    module_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    module_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    specialty_id = table.Column<Guid>(type: "uuid", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    access_level = table.Column<int>(type: "integer", nullable: false, defaultValueSql: "1"),
                    required_permissions = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    display_order = table.Column<int>(type: "integer", nullable: false, defaultValueSql: "0"),
                    icon_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    navigation_path = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    SpecialtyId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_module_configurations", x => x.id);
                    table.ForeignKey(
                        name: "FK_module_configurations_specialties_SpecialtyId1",
                        column: x => x.SpecialtyId1,
                        principalTable: "specialties",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_module_configurations_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_module_configurations_specialty",
                        column: x => x.specialty_id,
                        principalTable: "specialties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_module_configurations_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "reception_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    arrival_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    reason_for_visit = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    triage_level = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    assigned_specialty_id = table.Column<Guid>(type: "uuid", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    received_by = table.Column<Guid>(type: "uuid", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    PatientId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    AssignedSpecialtyId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reception_records", x => x.id);
                    table.ForeignKey(
                        name: "FK_reception_records_patients_PatientId1",
                        column: x => x.PatientId1,
                        principalTable: "patients",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_reception_records_specialties_AssignedSpecialtyId1",
                        column: x => x.AssignedSpecialtyId1,
                        principalTable: "specialties",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_reception_records_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reception_records_patient",
                        column: x => x.patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reception_records_specialty",
                        column: x => x.assigned_specialty_id,
                        principalTable: "specialties",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reception_records_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "surgery_schedules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    surgeon_id = table.Column<Guid>(type: "uuid", nullable: false),
                    anesthesiologist_id = table.Column<Guid>(type: "uuid", nullable: true),
                    scheduled_date_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    actual_start_date_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    actual_end_date_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    priority = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    operating_room_number = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    preoperative_diagnosis = table.Column<string>(type: "text", nullable: true),
                    preoperative_notes = table.Column<string>(type: "text", nullable: true),
                    intraoperative_notes = table.Column<string>(type: "text", nullable: true),
                    postoperative_notes = table.Column<string>(type: "text", nullable: true),
                    PatientId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    SurgeryId = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_surgery_schedules", x => x.id);
                    table.ForeignKey(
                        name: "FK_surgery_schedules_patients_PatientId1",
                        column: x => x.PatientId1,
                        principalTable: "patients",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_surgery_schedules_surgeries_SurgeryId",
                        column: x => x.SurgeryId,
                        principalTable: "surgeries",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_surgery_schedules_anesthesiologist",
                        column: x => x.anesthesiologist_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgery_schedules_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgery_schedules_patient",
                        column: x => x.patient_id,
                        principalTable: "patients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgery_schedules_surgeon",
                        column: x => x.surgeon_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgery_schedules_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "prescription_dispensing",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    medical_record_id = table.Column<Guid>(type: "uuid", nullable: false),
                    batch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    quantity_dispensed = table.Column<int>(type: "integer", nullable: false),
                    quantity_prescribed = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    note_to_doctor = table.Column<string>(type: "text", nullable: true),
                    dispensed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    pharmacist_id = table.Column<Guid>(type: "uuid", nullable: false),
                    batch_expiration_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    MedicalRecordId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    BatchId1 = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_prescription_dispensing", x => x.id);
                    table.ForeignKey(
                        name: "FK_prescription_dispensing_medical_records_MedicalRecordId1",
                        column: x => x.MedicalRecordId1,
                        principalTable: "medical_records",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_prescription_dispensing_product_batches_BatchId1",
                        column: x => x.BatchId1,
                        principalTable: "product_batches",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_prescription_dispensing_batch",
                        column: x => x.batch_id,
                        principalTable: "product_batches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_prescription_dispensing_medical_record",
                        column: x => x.medical_record_id,
                        principalTable: "medical_records",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock_movements",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    batch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    movement_type = table.Column<int>(type: "integer", nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    movement_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    justification_text = table.Column<string>(type: "text", nullable: true),
                    reference_document = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    operator_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    BatchId1 = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_movements", x => x.id);
                    table.ForeignKey(
                        name: "FK_stock_movements_product_batches_BatchId1",
                        column: x => x.BatchId1,
                        principalTable: "product_batches",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_stock_movements_batch",
                        column: x => x.batch_id,
                        principalTable: "product_batches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "license_distributions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    admin_registration_id = table.Column<Guid>(type: "uuid", nullable: false),
                    hwid_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    LicenseKeyContent = table.Column<string>(type: "text", nullable: true),
                    LicenseKeyFileName = table.Column<string>(type: "text", nullable: true),
                    request_id = table.Column<Guid>(type: "uuid", nullable: true),
                    RequestId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    distributed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    distribution_method = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    activated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    revoked_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    revocation_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    AdminRegistrationId1 = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_license_distributions", x => x.id);
                    table.ForeignKey(
                        name: "FK_license_distributions_admin_registrations_AdminRegistration~",
                        column: x => x.AdminRegistrationId1,
                        principalTable: "admin_registrations",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_license_distributions_license_requests_RequestId1",
                        column: x => x.RequestId1,
                        principalTable: "license_requests",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_license_distributions_admin",
                        column: x => x.admin_registration_id,
                        principalTable: "admin_registrations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_license_distributions_request",
                        column: x => x.request_id,
                        principalTable: "license_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "imaging_order_studies",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    imaging_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    imaging_study_id = table.Column<Guid>(type: "uuid", nullable: false),
                    applied_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    ImagingOrderId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    ImagingStudyId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imaging_order_studies", x => x.id);
                    table.ForeignKey(
                        name: "FK_imaging_order_studies_imaging_orders_ImagingOrderId1",
                        column: x => x.ImagingOrderId1,
                        principalTable: "imaging_orders",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_imaging_order_studies_imaging_studies_ImagingStudyId1",
                        column: x => x.ImagingStudyId1,
                        principalTable: "imaging_studies",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_imaging_order_studies_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_imaging_order_studies_order",
                        column: x => x.imaging_order_id,
                        principalTable: "imaging_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_imaging_order_studies_study",
                        column: x => x.imaging_study_id,
                        principalTable: "imaging_studies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_imaging_order_studies_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "imaging_results",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    imaging_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    imaging_study_id = table.Column<Guid>(type: "uuid", nullable: false),
                    findings = table.Column<string>(type: "text", nullable: false),
                    conclusions = table.Column<string>(type: "text", nullable: false),
                    image_file_path = table.Column<string>(type: "text", nullable: true),
                    interpreted_by = table.Column<Guid>(type: "uuid", nullable: false),
                    interpretation_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    ImagingOrderId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    ImagingStudyId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imaging_results", x => x.id);
                    table.ForeignKey(
                        name: "FK_imaging_results_imaging_orders_ImagingOrderId1",
                        column: x => x.ImagingOrderId1,
                        principalTable: "imaging_orders",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_imaging_results_imaging_studies_ImagingStudyId1",
                        column: x => x.ImagingStudyId1,
                        principalTable: "imaging_studies",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_imaging_results_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_imaging_results_interpreter",
                        column: x => x.interpreted_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_imaging_results_order",
                        column: x => x.imaging_order_id,
                        principalTable: "imaging_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_imaging_results_study",
                        column: x => x.imaging_study_id,
                        principalTable: "imaging_studies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_imaging_results_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "lab_order_tests",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    lab_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    lab_test_id = table.Column<Guid>(type: "uuid", nullable: false),
                    applied_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    LabOrderId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    LabTestId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lab_order_tests", x => x.id);
                    table.ForeignKey(
                        name: "FK_lab_order_tests_lab_orders_LabOrderId1",
                        column: x => x.LabOrderId1,
                        principalTable: "lab_orders",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_lab_order_tests_lab_tests_LabTestId1",
                        column: x => x.LabTestId1,
                        principalTable: "lab_tests",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_lab_order_tests_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lab_order_tests_order",
                        column: x => x.lab_order_id,
                        principalTable: "lab_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_lab_order_tests_test",
                        column: x => x.lab_test_id,
                        principalTable: "lab_tests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lab_order_tests_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "lab_results",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    lab_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    lab_test_id = table.Column<Guid>(type: "uuid", nullable: false),
                    parameter_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    value = table.Column<string>(type: "text", nullable: false),
                    unit = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    reference_range = table.Column<string>(type: "text", nullable: true),
                    is_abnormal = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    notes = table.Column<string>(type: "text", nullable: true),
                    performed_by = table.Column<Guid>(type: "uuid", nullable: false),
                    analysis_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LabOrderId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    LabTestId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lab_results", x => x.id);
                    table.ForeignKey(
                        name: "FK_lab_results_lab_orders_LabOrderId1",
                        column: x => x.LabOrderId1,
                        principalTable: "lab_orders",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_lab_results_lab_tests_LabTestId1",
                        column: x => x.LabTestId1,
                        principalTable: "lab_tests",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_lab_results_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lab_results_order",
                        column: x => x.lab_order_id,
                        principalTable: "lab_orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_lab_results_performer",
                        column: x => x.performed_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lab_results_test",
                        column: x => x.lab_test_id,
                        principalTable: "lab_tests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lab_results_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "surgery_schedule_procedures",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    surgery_schedule_id = table.Column<Guid>(type: "uuid", nullable: false),
                    surgery_id = table.Column<Guid>(type: "uuid", nullable: false),
                    applied_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    SurgeryScheduleId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    SurgeryId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_surgery_schedule_procedures", x => x.id);
                    table.ForeignKey(
                        name: "FK_surgery_schedule_procedures_surgeries_SurgeryId1",
                        column: x => x.SurgeryId1,
                        principalTable: "surgeries",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_surgery_schedule_procedures_surgery_schedules_SurgerySchedu~",
                        column: x => x.SurgeryScheduleId1,
                        principalTable: "surgery_schedules",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_surgery_schedule_procedures_creator",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgery_schedule_procedures_schedule",
                        column: x => x.surgery_schedule_id,
                        principalTable: "surgery_schedules",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_surgery_schedule_procedures_surgery",
                        column: x => x.surgery_id,
                        principalTable: "surgeries",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_surgery_schedule_procedures_updater",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_access_logs_granted",
                table: "access_logs",
                column: "granted");

            migrationBuilder.CreateIndex(
                name: "ix_access_logs_granted_attempt",
                table: "access_logs",
                columns: new[] { "granted", "attempt_at" },
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ix_access_logs_user_attempt",
                table: "access_logs",
                columns: new[] { "user_id", "attempt_at" },
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ix_access_logs_user_id",
                table: "access_logs",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_access_logs_UserId1",
                table: "access_logs",
                column: "UserId1");

            migrationBuilder.CreateIndex(
                name: "IX_AccessAuditRecords_ImmutableAuditLogId",
                table: "AccessAuditRecords",
                column: "ImmutableAuditLogId");

            migrationBuilder.CreateIndex(
                name: "ix_admin_registrations_is_active",
                table: "admin_registrations",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_admin_registrations_membership_level",
                table: "admin_registrations",
                column: "membership_level");

            migrationBuilder.CreateIndex(
                name: "ix_admin_registrations_user_id",
                table: "admin_registrations",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_admin_registrations_UserId1",
                table: "admin_registrations",
                column: "UserId1");

            migrationBuilder.CreateIndex(
                name: "ix_appointments_date",
                table: "appointments",
                column: "appointment_date");

            migrationBuilder.CreateIndex(
                name: "ix_appointments_doctor_date",
                table: "appointments",
                columns: new[] { "doctor_id", "appointment_date" });

            migrationBuilder.CreateIndex(
                name: "ix_appointments_patient_id",
                table: "appointments",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "IX_appointments_PatientId1",
                table: "appointments",
                column: "PatientId1");

            migrationBuilder.CreateIndex(
                name: "ix_arco_requests_due_at",
                table: "arco_requests",
                column: "due_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_arco_requests_patient_id",
                table: "arco_requests",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "ix_arco_requests_status",
                table: "arco_requests",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_created_at",
                table: "audit_logs",
                column: "created_at",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_entity",
                table: "audit_logs",
                columns: new[] { "entity_type", "entity_id" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_entity_type",
                table: "audit_logs",
                column: "entity_type");

            migrationBuilder.CreateIndex(
                name: "ix_billing_concepts_name",
                table: "billing_concepts",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cash_register_sessions_previous_session_id",
                table: "cash_register_sessions",
                column: "previous_session_id");

            migrationBuilder.CreateIndex(
                name: "IX_cash_register_sessions_PreviousSessionId1",
                table: "cash_register_sessions",
                column: "PreviousSessionId1");

            migrationBuilder.CreateIndex(
                name: "ix_cash_sessions_cashier_status",
                table: "cash_register_sessions",
                columns: new[] { "cashier_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_cash_transactions_CashRegisterSessionId1",
                table: "cash_transactions",
                column: "CashRegisterSessionId1");

            migrationBuilder.CreateIndex(
                name: "IX_cash_transactions_created_by",
                table: "cash_transactions",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_cash_transactions_patient_id",
                table: "cash_transactions",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "IX_cash_transactions_PatientId1",
                table: "cash_transactions",
                column: "PatientId1");

            migrationBuilder.CreateIndex(
                name: "IX_cash_transactions_performed_by",
                table: "cash_transactions",
                column: "performed_by");

            migrationBuilder.CreateIndex(
                name: "ix_cash_transactions_session_id",
                table: "cash_transactions",
                column: "cash_register_session_id");

            migrationBuilder.CreateIndex(
                name: "ix_cash_transactions_transaction_time",
                table: "cash_transactions",
                column: "transaction_time");

            migrationBuilder.CreateIndex(
                name: "ix_cash_transactions_transaction_type",
                table: "cash_transactions",
                column: "transaction_type");

            migrationBuilder.CreateIndex(
                name: "IX_cash_transactions_updated_by",
                table: "cash_transactions",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ix_clinical_amendments_amended_at",
                table: "clinical_amendments",
                column: "amended_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_clinical_amendments_medical_record",
                table: "clinical_amendments",
                column: "medical_record_id");

            migrationBuilder.CreateIndex(
                name: "ix_consent_records_accepted_at",
                table: "consent_records",
                column: "accepted_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_consent_records_subject_id",
                table: "consent_records",
                column: "subject_id");

            migrationBuilder.CreateIndex(
                name: "IX_ConsultorioBillings_ServiceCatalogId",
                table: "ConsultorioBillings",
                column: "ServiceCatalogId");

            migrationBuilder.CreateIndex(
                name: "IX_doctor_titles_created_by",
                table: "doctor_titles",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_doctor_titles_CreatorId",
                table: "doctor_titles",
                column: "CreatorId");

            migrationBuilder.CreateIndex(
                name: "ix_doctor_titles_specialty_id",
                table: "doctor_titles",
                column: "specialty_id");

            migrationBuilder.CreateIndex(
                name: "ix_doctor_titles_specialty_title",
                table: "doctor_titles",
                columns: new[] { "specialty_id", "title" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_doctor_titles_SpecialtyId1",
                table: "doctor_titles",
                column: "SpecialtyId1");

            migrationBuilder.CreateIndex(
                name: "ix_emergency_visits_arrival_time",
                table: "emergency_visits",
                column: "arrival_time");

            migrationBuilder.CreateIndex(
                name: "IX_emergency_visits_attending_physician_id",
                table: "emergency_visits",
                column: "attending_physician_id");

            migrationBuilder.CreateIndex(
                name: "IX_emergency_visits_created_by",
                table: "emergency_visits",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_emergency_visits_patient_id",
                table: "emergency_visits",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "IX_emergency_visits_PatientId1",
                table: "emergency_visits",
                column: "PatientId1");

            migrationBuilder.CreateIndex(
                name: "ix_emergency_visits_status",
                table: "emergency_visits",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_emergency_visits_triage_level",
                table: "emergency_visits",
                column: "triage_level");

            migrationBuilder.CreateIndex(
                name: "IX_emergency_visits_updated_by",
                table: "emergency_visits",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ix_faqs_category",
                table: "faqs",
                column: "category");

            migrationBuilder.CreateIndex(
                name: "IX_faqs_created_by",
                table: "faqs",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_faqs_help_article_id",
                table: "faqs",
                column: "help_article_id");

            migrationBuilder.CreateIndex(
                name: "IX_faqs_HelpArticleId1",
                table: "faqs",
                column: "HelpArticleId1");

            migrationBuilder.CreateIndex(
                name: "ix_faqs_is_active",
                table: "faqs",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_faqs_updated_by",
                table: "faqs",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ix_help_articles_category",
                table: "help_articles",
                column: "category");

            migrationBuilder.CreateIndex(
                name: "IX_help_articles_created_by",
                table: "help_articles",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_help_articles_is_featured",
                table: "help_articles",
                column: "is_featured");

            migrationBuilder.CreateIndex(
                name: "ix_help_articles_is_published",
                table: "help_articles",
                column: "is_published");

            migrationBuilder.CreateIndex(
                name: "IX_help_articles_updated_by",
                table: "help_articles",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "IX_imaging_order_studies_created_by",
                table: "imaging_order_studies",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_imaging_order_studies_ImagingOrderId1",
                table: "imaging_order_studies",
                column: "ImagingOrderId1");

            migrationBuilder.CreateIndex(
                name: "IX_imaging_order_studies_ImagingStudyId1",
                table: "imaging_order_studies",
                column: "ImagingStudyId1");

            migrationBuilder.CreateIndex(
                name: "ix_imaging_order_studies_order_id",
                table: "imaging_order_studies",
                column: "imaging_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_imaging_order_studies_study_id",
                table: "imaging_order_studies",
                column: "imaging_study_id");

            migrationBuilder.CreateIndex(
                name: "IX_imaging_order_studies_updated_by",
                table: "imaging_order_studies",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "IX_imaging_orders_created_by",
                table: "imaging_orders",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_imaging_orders_ImagingStudyId",
                table: "imaging_orders",
                column: "ImagingStudyId");

            migrationBuilder.CreateIndex(
                name: "ix_imaging_orders_patient_id",
                table: "imaging_orders",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "IX_imaging_orders_PatientId1",
                table: "imaging_orders",
                column: "PatientId1");

            migrationBuilder.CreateIndex(
                name: "ix_imaging_orders_priority",
                table: "imaging_orders",
                column: "priority");

            migrationBuilder.CreateIndex(
                name: "ix_imaging_orders_request_date",
                table: "imaging_orders",
                column: "request_date");

            migrationBuilder.CreateIndex(
                name: "IX_imaging_orders_requesting_physician_id",
                table: "imaging_orders",
                column: "requesting_physician_id");

            migrationBuilder.CreateIndex(
                name: "ix_imaging_orders_status",
                table: "imaging_orders",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_imaging_orders_updated_by",
                table: "imaging_orders",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "IX_imaging_results_created_by",
                table: "imaging_results",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_imaging_results_ImagingOrderId1",
                table: "imaging_results",
                column: "ImagingOrderId1");

            migrationBuilder.CreateIndex(
                name: "IX_imaging_results_ImagingStudyId1",
                table: "imaging_results",
                column: "ImagingStudyId1");

            migrationBuilder.CreateIndex(
                name: "ix_imaging_results_interpretation_date",
                table: "imaging_results",
                column: "interpretation_date");

            migrationBuilder.CreateIndex(
                name: "IX_imaging_results_interpreted_by",
                table: "imaging_results",
                column: "interpreted_by");

            migrationBuilder.CreateIndex(
                name: "ix_imaging_results_order_id",
                table: "imaging_results",
                column: "imaging_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_imaging_results_study_id",
                table: "imaging_results",
                column: "imaging_study_id");

            migrationBuilder.CreateIndex(
                name: "IX_imaging_results_updated_by",
                table: "imaging_results",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "IX_imaging_studies_created_by",
                table: "imaging_studies",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_imaging_studies_modality",
                table: "imaging_studies",
                column: "modality");

            migrationBuilder.CreateIndex(
                name: "ix_imaging_studies_study_code",
                table: "imaging_studies",
                column: "study_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_imaging_studies_updated_by",
                table: "imaging_studies",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ix_inpatient_admissions_admission_date",
                table: "inpatient_admissions",
                column: "admission_date");

            migrationBuilder.CreateIndex(
                name: "IX_inpatient_admissions_attending_physician_id",
                table: "inpatient_admissions",
                column: "attending_physician_id");

            migrationBuilder.CreateIndex(
                name: "IX_inpatient_admissions_created_by",
                table: "inpatient_admissions",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_inpatient_admissions_patient_id",
                table: "inpatient_admissions",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "IX_inpatient_admissions_PatientId1",
                table: "inpatient_admissions",
                column: "PatientId1");

            migrationBuilder.CreateIndex(
                name: "ix_inpatient_admissions_room_number",
                table: "inpatient_admissions",
                column: "room_number");

            migrationBuilder.CreateIndex(
                name: "ix_inpatient_admissions_status",
                table: "inpatient_admissions",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_inpatient_admissions_updated_by",
                table: "inpatient_admissions",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceItem_InvoiceId",
                table: "InvoiceItem",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_lab_order_tests_created_by",
                table: "lab_order_tests",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_lab_order_tests_LabOrderId1",
                table: "lab_order_tests",
                column: "LabOrderId1");

            migrationBuilder.CreateIndex(
                name: "IX_lab_order_tests_LabTestId1",
                table: "lab_order_tests",
                column: "LabTestId1");

            migrationBuilder.CreateIndex(
                name: "ix_lab_order_tests_order_id",
                table: "lab_order_tests",
                column: "lab_order_id");

            migrationBuilder.CreateIndex(
                name: "ix_lab_order_tests_test_id",
                table: "lab_order_tests",
                column: "lab_test_id");

            migrationBuilder.CreateIndex(
                name: "IX_lab_order_tests_updated_by",
                table: "lab_order_tests",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "IX_lab_orders_created_by",
                table: "lab_orders",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_lab_orders_LabTestId",
                table: "lab_orders",
                column: "LabTestId");

            migrationBuilder.CreateIndex(
                name: "ix_lab_orders_patient_id",
                table: "lab_orders",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "IX_lab_orders_PatientId1",
                table: "lab_orders",
                column: "PatientId1");

            migrationBuilder.CreateIndex(
                name: "ix_lab_orders_priority",
                table: "lab_orders",
                column: "priority");

            migrationBuilder.CreateIndex(
                name: "ix_lab_orders_request_date",
                table: "lab_orders",
                column: "request_date");

            migrationBuilder.CreateIndex(
                name: "IX_lab_orders_requesting_physician_id",
                table: "lab_orders",
                column: "requesting_physician_id");

            migrationBuilder.CreateIndex(
                name: "ix_lab_orders_status",
                table: "lab_orders",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_lab_orders_updated_by",
                table: "lab_orders",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ix_lab_results_analysis_date",
                table: "lab_results",
                column: "analysis_date");

            migrationBuilder.CreateIndex(
                name: "IX_lab_results_created_by",
                table: "lab_results",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_lab_results_LabOrderId1",
                table: "lab_results",
                column: "LabOrderId1");

            migrationBuilder.CreateIndex(
                name: "IX_lab_results_LabTestId1",
                table: "lab_results",
                column: "LabTestId1");

            migrationBuilder.CreateIndex(
                name: "ix_lab_results_order_id",
                table: "lab_results",
                column: "lab_order_id");

            migrationBuilder.CreateIndex(
                name: "IX_lab_results_performed_by",
                table: "lab_results",
                column: "performed_by");

            migrationBuilder.CreateIndex(
                name: "ix_lab_results_test_id",
                table: "lab_results",
                column: "lab_test_id");

            migrationBuilder.CreateIndex(
                name: "IX_lab_results_updated_by",
                table: "lab_results",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ix_lab_tests_category",
                table: "lab_tests",
                column: "category");

            migrationBuilder.CreateIndex(
                name: "IX_lab_tests_created_by",
                table: "lab_tests",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_lab_tests_test_code",
                table: "lab_tests",
                column: "test_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_lab_tests_updated_by",
                table: "lab_tests",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ix_license_distributions_admin_hwid",
                table: "license_distributions",
                columns: new[] { "admin_registration_id", "hwid_hash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_license_distributions_admin_id",
                table: "license_distributions",
                column: "admin_registration_id");

            migrationBuilder.CreateIndex(
                name: "IX_license_distributions_AdminRegistrationId1",
                table: "license_distributions",
                column: "AdminRegistrationId1");

            migrationBuilder.CreateIndex(
                name: "ix_license_distributions_hwid",
                table: "license_distributions",
                column: "hwid_hash");

            migrationBuilder.CreateIndex(
                name: "ix_license_distributions_is_active",
                table: "license_distributions",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_license_distributions_request_id",
                table: "license_distributions",
                column: "request_id");

            migrationBuilder.CreateIndex(
                name: "IX_license_distributions_RequestId1",
                table: "license_distributions",
                column: "RequestId1");

            migrationBuilder.CreateIndex(
                name: "ix_license_requests_admin_hwid",
                table: "license_requests",
                columns: new[] { "admin_registration_id", "hwid_hash" });

            migrationBuilder.CreateIndex(
                name: "ix_license_requests_admin_id",
                table: "license_requests",
                column: "admin_registration_id");

            migrationBuilder.CreateIndex(
                name: "IX_license_requests_AdminRegistrationId1",
                table: "license_requests",
                column: "AdminRegistrationId1");

            migrationBuilder.CreateIndex(
                name: "ix_license_requests_hwid",
                table: "license_requests",
                column: "hwid_hash");

            migrationBuilder.CreateIndex(
                name: "ix_license_requests_status",
                table: "license_requests",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_license_requests_status_requested",
                table: "license_requests",
                columns: new[] { "status", "requested_at" },
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ix_login_attempts_fingerprint",
                table: "login_attempts",
                column: "machine_fingerprint_hash");

            migrationBuilder.CreateIndex(
                name: "ix_login_attempts_username",
                table: "login_attempts",
                column: "username");

            migrationBuilder.CreateIndex(
                name: "ix_login_attempts_username_attempt",
                table: "login_attempts",
                columns: new[] { "username", "attempt_at" },
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ix_medical_records_doctor_id",
                table: "medical_records",
                column: "doctor_id");

            migrationBuilder.CreateIndex(
                name: "ix_medical_records_patient_created",
                table: "medical_records",
                columns: new[] { "patient_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_medical_records_patient_id",
                table: "medical_records",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "IX_medical_records_PatientId1",
                table: "medical_records",
                column: "PatientId1");

            migrationBuilder.CreateIndex(
                name: "IX_medication_dosage_tables_created_by",
                table: "medication_dosage_tables",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_medication_dosage_tables_medication_name",
                table: "medication_dosage_tables",
                column: "medication_name");

            migrationBuilder.CreateIndex(
                name: "ix_medication_dosage_tables_sex",
                table: "medication_dosage_tables",
                column: "sex");

            migrationBuilder.CreateIndex(
                name: "IX_medication_dosage_tables_updated_by",
                table: "medication_dosage_tables",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ix_medication_dosage_tables_weight_range",
                table: "medication_dosage_tables",
                columns: new[] { "weight_min_kg", "weight_max_kg" });

            migrationBuilder.CreateIndex(
                name: "IX_medication_inventories_created_by",
                table: "medication_inventories",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_medication_inventories_expiration_date",
                table: "medication_inventories",
                column: "next_expiration_date");

            migrationBuilder.CreateIndex(
                name: "ix_medication_inventories_medication_code",
                table: "medication_inventories",
                column: "medication_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_medication_inventories_medication_name",
                table: "medication_inventories",
                column: "medication_name");

            migrationBuilder.CreateIndex(
                name: "IX_medication_inventories_updated_by",
                table: "medication_inventories",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "IX_module_configurations_created_by",
                table: "module_configurations",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_module_configurations_is_active",
                table: "module_configurations",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_module_configurations_module_code",
                table: "module_configurations",
                column: "module_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_module_configurations_specialty_id",
                table: "module_configurations",
                column: "specialty_id");

            migrationBuilder.CreateIndex(
                name: "IX_module_configurations_SpecialtyId1",
                table: "module_configurations",
                column: "SpecialtyId1");

            migrationBuilder.CreateIndex(
                name: "IX_module_configurations_updated_by",
                table: "module_configurations",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "IX_OrderTags_OrderAlertId",
                table: "OrderTags",
                column: "OrderAlertId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderWorkflows_OrderAlertId",
                table: "OrderWorkflows",
                column: "OrderAlertId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_password_history_user_changed",
                table: "password_history",
                columns: new[] { "user_id", "changed_at" },
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ix_password_history_user_id",
                table: "password_history",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_password_history_UserId1",
                table: "password_history",
                column: "UserId1");

            migrationBuilder.CreateIndex(
                name: "ix_patient_consents_patient_id",
                table: "patient_consents",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "ix_patient_consents_status",
                table: "patient_consents",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_patients_cedula_unique_where_not_null",
                table: "patients",
                column: "cedula",
                unique: true,
                filter: "cedula IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_patients_created_at",
                table: "patients",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "IX_payment_records_concept_id",
                table: "payment_records",
                column: "concept_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_records_ConceptId1",
                table: "payment_records",
                column: "ConceptId1");

            migrationBuilder.CreateIndex(
                name: "ix_payment_records_folio",
                table: "payment_records",
                column: "folio",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payment_records_patient",
                table: "payment_records",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "ix_permissions_code",
                table: "permissions",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_permissions_module_level",
                table: "permissions",
                columns: new[] { "module", "level" });

            migrationBuilder.CreateIndex(
                name: "ix_prescription_dispensing_batch",
                table: "prescription_dispensing",
                column: "batch_id");

            migrationBuilder.CreateIndex(
                name: "IX_prescription_dispensing_BatchId1",
                table: "prescription_dispensing",
                column: "BatchId1");

            migrationBuilder.CreateIndex(
                name: "ix_prescription_dispensing_medical_record",
                table: "prescription_dispensing",
                column: "medical_record_id");

            migrationBuilder.CreateIndex(
                name: "IX_prescription_dispensing_MedicalRecordId1",
                table: "prescription_dispensing",
                column: "MedicalRecordId1");

            migrationBuilder.CreateIndex(
                name: "ix_prescription_dispensing_status",
                table: "prescription_dispensing",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_print_audit_user",
                table: "print_jobs",
                column: "requested_by");

            migrationBuilder.CreateIndex(
                name: "ix_print_document",
                table: "print_jobs",
                column: "document_id");

            migrationBuilder.CreateIndex(
                name: "IX_print_jobs_RequesterId",
                table: "print_jobs",
                column: "RequesterId");

            migrationBuilder.CreateIndex(
                name: "ix_print_watermark",
                table: "print_jobs",
                column: "secure_watermark_token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrintAuditRecords_ImmutableAuditLogId",
                table: "PrintAuditRecords",
                column: "ImmutableAuditLogId");

            migrationBuilder.CreateIndex(
                name: "ix_product_batches_product_batch",
                table: "product_batches",
                columns: new[] { "product_id", "batch_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_product_batches_ProductId1",
                table: "product_batches",
                column: "ProductId1");

            migrationBuilder.CreateIndex(
                name: "ix_stock_batches",
                table: "product_batches",
                columns: new[] { "product_id", "expiration_date" });

            migrationBuilder.CreateIndex(
                name: "ix_products_barcode",
                table: "products",
                column: "barcode");

            migrationBuilder.CreateIndex(
                name: "ix_products_code",
                table: "products",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_products_is_deleted",
                table: "products",
                column: "is_deleted");

            migrationBuilder.CreateIndex(
                name: "IX_purchase_order_items_PurchaseOrderId",
                table: "purchase_order_items",
                column: "PurchaseOrderId");

            migrationBuilder.CreateIndex(
                name: "ix_reception_records_arrival_time",
                table: "reception_records",
                column: "arrival_time");

            migrationBuilder.CreateIndex(
                name: "IX_reception_records_assigned_specialty_id",
                table: "reception_records",
                column: "assigned_specialty_id");

            migrationBuilder.CreateIndex(
                name: "IX_reception_records_AssignedSpecialtyId1",
                table: "reception_records",
                column: "AssignedSpecialtyId1");

            migrationBuilder.CreateIndex(
                name: "IX_reception_records_created_by",
                table: "reception_records",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_reception_records_patient_id",
                table: "reception_records",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "IX_reception_records_PatientId1",
                table: "reception_records",
                column: "PatientId1");

            migrationBuilder.CreateIndex(
                name: "ix_reception_records_status",
                table: "reception_records",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_reception_records_triage_level",
                table: "reception_records",
                column: "triage_level");

            migrationBuilder.CreateIndex(
                name: "IX_reception_records_updated_by",
                table: "reception_records",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ix_resource_allocations_admission_id",
                table: "resource_allocations",
                column: "admission_id");

            migrationBuilder.CreateIndex(
                name: "IX_resource_allocations_AdmissionId1",
                table: "resource_allocations",
                column: "AdmissionId1");

            migrationBuilder.CreateIndex(
                name: "ix_resource_allocations_allocated_at",
                table: "resource_allocations",
                column: "allocated_at");

            migrationBuilder.CreateIndex(
                name: "IX_resource_allocations_allocated_by",
                table: "resource_allocations",
                column: "allocated_by");

            migrationBuilder.CreateIndex(
                name: "IX_resource_allocations_created_by",
                table: "resource_allocations",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_resource_allocations_resource_type",
                table: "resource_allocations",
                column: "resource_type");

            migrationBuilder.CreateIndex(
                name: "IX_resource_allocations_updated_by",
                table: "resource_allocations",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "IX_role_permissions_permission_id",
                table: "role_permissions",
                column: "permission_id");

            migrationBuilder.CreateIndex(
                name: "ix_role_permissions_role_permission",
                table: "role_permissions",
                columns: new[] { "role_id", "permission_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_roles_code",
                table: "roles",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_sale_items_sale_id",
                table: "sale_items",
                column: "sale_id");

            migrationBuilder.CreateIndex(
                name: "ix_sales_date",
                table: "sales",
                column: "sale_date");

            migrationBuilder.CreateIndex(
                name: "ix_security_questions_user_id",
                table: "security_questions",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_security_questions_user_question",
                table: "security_questions",
                columns: new[] { "user_id", "question_index" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_security_questions_UserId1",
                table: "security_questions",
                column: "UserId1");

            migrationBuilder.CreateIndex(
                name: "ix_specialties_code",
                table: "specialties",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_specialties_created_by",
                table: "specialties",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_specialties_CreatorId",
                table: "specialties",
                column: "CreatorId");

            migrationBuilder.CreateIndex(
                name: "ix_specialties_is_active",
                table: "specialties",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_specialties_updated_by",
                table: "specialties",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "IX_specialties_UpdaterId",
                table: "specialties",
                column: "UpdaterId");

            migrationBuilder.CreateIndex(
                name: "ix_stock_chain",
                table: "stock_movements",
                columns: new[] { "batch_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_BatchId1",
                table: "stock_movements",
                column: "BatchId1");

            migrationBuilder.CreateIndex(
                name: "ix_surgeries_category",
                table: "surgeries",
                column: "category");

            migrationBuilder.CreateIndex(
                name: "IX_surgeries_created_by",
                table: "surgeries",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_surgeries_procedure_code",
                table: "surgeries",
                column: "procedure_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_surgeries_updated_by",
                table: "surgeries",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "IX_surgery_schedule_procedures_created_by",
                table: "surgery_schedule_procedures",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_surgery_schedule_procedures_schedule_id",
                table: "surgery_schedule_procedures",
                column: "surgery_schedule_id");

            migrationBuilder.CreateIndex(
                name: "ix_surgery_schedule_procedures_surgery_id",
                table: "surgery_schedule_procedures",
                column: "surgery_id");

            migrationBuilder.CreateIndex(
                name: "IX_surgery_schedule_procedures_SurgeryId1",
                table: "surgery_schedule_procedures",
                column: "SurgeryId1");

            migrationBuilder.CreateIndex(
                name: "IX_surgery_schedule_procedures_SurgeryScheduleId1",
                table: "surgery_schedule_procedures",
                column: "SurgeryScheduleId1");

            migrationBuilder.CreateIndex(
                name: "IX_surgery_schedule_procedures_updated_by",
                table: "surgery_schedule_procedures",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "IX_surgery_schedules_anesthesiologist_id",
                table: "surgery_schedules",
                column: "anesthesiologist_id");

            migrationBuilder.CreateIndex(
                name: "IX_surgery_schedules_created_by",
                table: "surgery_schedules",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_surgery_schedules_operating_room",
                table: "surgery_schedules",
                column: "operating_room_number");

            migrationBuilder.CreateIndex(
                name: "ix_surgery_schedules_patient_id",
                table: "surgery_schedules",
                column: "patient_id");

            migrationBuilder.CreateIndex(
                name: "IX_surgery_schedules_PatientId1",
                table: "surgery_schedules",
                column: "PatientId1");

            migrationBuilder.CreateIndex(
                name: "ix_surgery_schedules_priority",
                table: "surgery_schedules",
                column: "priority");

            migrationBuilder.CreateIndex(
                name: "ix_surgery_schedules_scheduled_date_time",
                table: "surgery_schedules",
                column: "scheduled_date_time");

            migrationBuilder.CreateIndex(
                name: "ix_surgery_schedules_status",
                table: "surgery_schedules",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_surgery_schedules_surgeon_id",
                table: "surgery_schedules",
                column: "surgeon_id");

            migrationBuilder.CreateIndex(
                name: "IX_surgery_schedules_SurgeryId",
                table: "surgery_schedules",
                column: "SurgeryId");

            migrationBuilder.CreateIndex(
                name: "IX_surgery_schedules_updated_by",
                table: "surgery_schedules",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "IX_user_preferences_created_by",
                table: "user_preferences",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_user_preferences_updated_by",
                table: "user_preferences",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ix_user_preferences_user_id",
                table: "user_preferences",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_preferences_UserId1",
                table: "user_preferences",
                column: "UserId1");

            migrationBuilder.CreateIndex(
                name: "ix_user_roles_revoked_at",
                table: "user_roles",
                column: "revoked_at");

            migrationBuilder.CreateIndex(
                name: "IX_user_roles_role_id",
                table: "user_roles",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_roles_user_id",
                table: "user_roles",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_roles_user_role",
                table: "user_roles",
                columns: new[] { "user_id", "role_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_sessions_fingerprint",
                table: "user_sessions",
                column: "machine_fingerprint_hash");

            migrationBuilder.CreateIndex(
                name: "ix_user_sessions_is_active",
                table: "user_sessions",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_user_sessions_token",
                table: "user_sessions",
                column: "session_token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_sessions_user_active",
                table: "user_sessions",
                columns: new[] { "user_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "ix_user_sessions_user_fingerprint_active",
                table: "user_sessions",
                columns: new[] { "user_id", "machine_fingerprint_hash", "is_active" });

            migrationBuilder.CreateIndex(
                name: "IX_user_sessions_UserId1",
                table: "user_sessions",
                column: "UserId1");

            migrationBuilder.CreateIndex(
                name: "ix_users_email",
                table: "users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_users_is_deleted",
                table: "users",
                column: "is_deleted");

            migrationBuilder.CreateIndex(
                name: "ix_users_username",
                table: "users",
                column: "username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_warehouse_sku",
                table: "warehouse_products",
                column: "sku_code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "access_logs");

            migrationBuilder.DropTable(
                name: "AccessAuditRecords");

            migrationBuilder.DropTable(
                name: "account_receivables");

            migrationBuilder.DropTable(
                name: "appointments");

            migrationBuilder.DropTable(
                name: "arco_requests");

            migrationBuilder.DropTable(
                name: "audit_logs");

            migrationBuilder.DropTable(
                name: "AuditBlockchain");

            migrationBuilder.DropTable(
                name: "cash_transactions");

            migrationBuilder.DropTable(
                name: "clinical_amendments");

            migrationBuilder.DropTable(
                name: "consent_records");

            migrationBuilder.DropTable(
                name: "ConsultorioBillings");

            migrationBuilder.DropTable(
                name: "doctor_titles");

            migrationBuilder.DropTable(
                name: "emergency_visits");

            migrationBuilder.DropTable(
                name: "faqs");

            migrationBuilder.DropTable(
                name: "HardwareBindings");

            migrationBuilder.DropTable(
                name: "imaging_order_studies");

            migrationBuilder.DropTable(
                name: "imaging_results");

            migrationBuilder.DropTable(
                name: "InvoiceItem");

            migrationBuilder.DropTable(
                name: "lab_order_tests");

            migrationBuilder.DropTable(
                name: "lab_results");

            migrationBuilder.DropTable(
                name: "license_distributions");

            migrationBuilder.DropTable(
                name: "Licenses");

            migrationBuilder.DropTable(
                name: "login_attempts");

            migrationBuilder.DropTable(
                name: "medication_dosage_tables");

            migrationBuilder.DropTable(
                name: "medication_inventories");

            migrationBuilder.DropTable(
                name: "module_configurations");

            migrationBuilder.DropTable(
                name: "OrderTags");

            migrationBuilder.DropTable(
                name: "OrderWorkflows");

            migrationBuilder.DropTable(
                name: "password_history");

            migrationBuilder.DropTable(
                name: "patient_consents");

            migrationBuilder.DropTable(
                name: "payment_records");

            migrationBuilder.DropTable(
                name: "prescription_dispensing");

            migrationBuilder.DropTable(
                name: "print_jobs");

            migrationBuilder.DropTable(
                name: "PrintAuditRecords");

            migrationBuilder.DropTable(
                name: "PrivacyNoticeAcceptances");

            migrationBuilder.DropTable(
                name: "products");

            migrationBuilder.DropTable(
                name: "purchase_order_items");

            migrationBuilder.DropTable(
                name: "reception_records");

            migrationBuilder.DropTable(
                name: "resource_allocations");

            migrationBuilder.DropTable(
                name: "role_permissions");

            migrationBuilder.DropTable(
                name: "sale_items");

            migrationBuilder.DropTable(
                name: "security_questions");

            migrationBuilder.DropTable(
                name: "stock_movements");

            migrationBuilder.DropTable(
                name: "surgery_schedule_procedures");

            migrationBuilder.DropTable(
                name: "user_preferences");

            migrationBuilder.DropTable(
                name: "user_roles");

            migrationBuilder.DropTable(
                name: "user_sessions");

            migrationBuilder.DropTable(
                name: "cash_register_sessions");

            migrationBuilder.DropTable(
                name: "ServiceCatalogs");

            migrationBuilder.DropTable(
                name: "help_articles");

            migrationBuilder.DropTable(
                name: "imaging_orders");

            migrationBuilder.DropTable(
                name: "Invoices");

            migrationBuilder.DropTable(
                name: "lab_orders");

            migrationBuilder.DropTable(
                name: "license_requests");

            migrationBuilder.DropTable(
                name: "OrderAlerts");

            migrationBuilder.DropTable(
                name: "billing_concepts");

            migrationBuilder.DropTable(
                name: "medical_records");

            migrationBuilder.DropTable(
                name: "ImmutableAuditLogs");

            migrationBuilder.DropTable(
                name: "purchase_orders");

            migrationBuilder.DropTable(
                name: "specialties");

            migrationBuilder.DropTable(
                name: "inpatient_admissions");

            migrationBuilder.DropTable(
                name: "permissions");

            migrationBuilder.DropTable(
                name: "sales");

            migrationBuilder.DropTable(
                name: "product_batches");

            migrationBuilder.DropTable(
                name: "surgery_schedules");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropTable(
                name: "imaging_studies");

            migrationBuilder.DropTable(
                name: "lab_tests");

            migrationBuilder.DropTable(
                name: "admin_registrations");

            migrationBuilder.DropTable(
                name: "warehouse_products");

            migrationBuilder.DropTable(
                name: "patients");

            migrationBuilder.DropTable(
                name: "surgeries");

            migrationBuilder.DropTable(
                name: "users");
        }
    }
}
