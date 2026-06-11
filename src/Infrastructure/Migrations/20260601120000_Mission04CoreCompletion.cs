using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OS.Infrastructure.Migrations
{
    public partial class Mission04CoreCompletion : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "clinical_terminology_codes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    system = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    display = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    locale = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_clinical_terminology_codes", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "ux_terminology_system_code",
                table: "clinical_terminology_codes",
                columns: new[] { "system", "code" },
                unique: true);

            migrationBuilder.CreateTable(
                name: "interop_message_envelopes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    protocol = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    message_type = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    payload = table.Column<string>(type: "text", nullable: false),
                    correlation_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: true),
                    direction = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    processed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    error_message = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_interop_message_envelopes", x => x.Id));

            migrationBuilder.CreateTable(
                name: "dicom_study_references",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    imaging_order_id = table.Column<Guid>(type: "uuid", nullable: true),
                    patient_id = table.Column<Guid>(type: "uuid", nullable: true),
                    study_instance_uid = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    series_instance_uid = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    sop_instance_uid = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    modality = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    pacs_endpoint = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    accession_number = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_dicom_study_references", x => x.Id));

            migrationBuilder.CreateTable(
                name: "lab_order_attachments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    lab_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file_name = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false),
                    content_type = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    storage_path = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: false),
                    source_system = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lab_order_attachments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_lab_order_attachments_lab_orders_lab_order_id",
                        column: x => x.lab_order_id,
                        principalTable: "lab_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "imaging_dicom_references",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    imaging_order_id = table.Column<Guid>(type: "uuid", nullable: false),
                    imaging_result_id = table.Column<Guid>(type: "uuid", nullable: true),
                    study_instance_uid = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    series_instance_uid = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    modality = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    pacs_endpoint = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imaging_dicom_references", x => x.Id);
                    table.ForeignKey(
                        name: "FK_imaging_dicom_references_imaging_orders_imaging_order_id",
                        column: x => x.imaging_order_id,
                        principalTable: "imaging_orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "imaging_dicom_references");
            migrationBuilder.DropTable(name: "lab_order_attachments");
            migrationBuilder.DropTable(name: "dicom_study_references");
            migrationBuilder.DropTable(name: "interop_message_envelopes");
            migrationBuilder.DropTable(name: "clinical_terminology_codes");
        }
    }
}
