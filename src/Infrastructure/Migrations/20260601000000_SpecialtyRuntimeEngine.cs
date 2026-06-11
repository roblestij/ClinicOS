using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OS.Infrastructure.Migrations
{
    public partial class SpecialtyRuntimeEngine : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ClinicalRuleBindings",
                table: "SpecialtyProfiles",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FieldDefinitions",
                table: "SpecialtyProfiles",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "LayoutDefinition",
                table: "SpecialtyProfiles",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PreventiveFollowUpBindings",
                table: "SpecialtyProfiles",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PrintTemplates",
                table: "SpecialtyProfiles",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TemplateBindings",
                table: "SpecialtyProfiles",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ValidationRules",
                table: "SpecialtyProfiles",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "ClinicalRuleBindings", table: "SpecialtyProfiles");
            migrationBuilder.DropColumn(name: "FieldDefinitions", table: "SpecialtyProfiles");
            migrationBuilder.DropColumn(name: "LayoutDefinition", table: "SpecialtyProfiles");
            migrationBuilder.DropColumn(name: "PreventiveFollowUpBindings", table: "SpecialtyProfiles");
            migrationBuilder.DropColumn(name: "PrintTemplates", table: "SpecialtyProfiles");
            migrationBuilder.DropColumn(name: "TemplateBindings", table: "SpecialtyProfiles");
            migrationBuilder.DropColumn(name: "ValidationRules", table: "SpecialtyProfiles");
        }
    }
}
