using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OS.Infrastructure.Migrations
{
    public partial class Mission05Productization : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "historical_record_separations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    entity_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    record_created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    separated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    retention_years = table.Column<int>(type: "integer", nullable: false),
                    awaiting_admin_decision = table.Column<bool>(type: "boolean", nullable: false),
                    separation_reason = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_historical_record_separations", x => x.Id));

            migrationBuilder.CreateTable(
                name: "oms_safety_checklists",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    surgery_schedule_id = table.Column<Guid>(type: "uuid", nullable: false),
                    Phase = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PatientIdentityConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    SiteMarked = table.Column<bool>(type: "boolean", nullable: false),
                    AnesthesiaSafetyCheck = table.Column<bool>(type: "boolean", nullable: false),
                    AnticipatedCriticalEvents = table.Column<bool>(type: "boolean", nullable: false),
                    TeamIntroduced = table.Column<bool>(type: "boolean", nullable: false),
                    ProphylacticAntibioticsGiven = table.Column<bool>(type: "boolean", nullable: false),
                    EssentialImagingReviewed = table.Column<bool>(type: "boolean", nullable: false),
                    InstrumentSpongeNeedleCountsCorrect = table.Column<bool>(type: "boolean", nullable: false),
                    SpecimenLabeled = table.Column<bool>(type: "boolean", nullable: false),
                    EquipmentProblemsAddressed = table.Column<bool>(type: "boolean", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    completed_by = table.Column<Guid>(type: "uuid", nullable: false),
                    completed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_oms_safety_checklists", x => x.Id);
                    table.ForeignKey(
                        name: "FK_oms_safety_checklists_surgery_schedules_surgery_schedule_id",
                        column: x => x.surgery_schedule_id,
                        principalTable: "surgery_schedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "surgery_schedule_team_members",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    surgery_schedule_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    personnel_id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_surgery_schedule_team_members", x => x.Id);
                    table.ForeignKey(
                        name: "FK_surgery_schedule_team_members_surgery_schedules_surgery_schedule_id",
                        column: x => x.surgery_schedule_id,
                        principalTable: "surgery_schedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "surgery_schedule_team_members");
            migrationBuilder.DropTable(name: "oms_safety_checklists");
            migrationBuilder.DropTable(name: "historical_record_separations");
        }
    }
}
