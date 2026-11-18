using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportConnect.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDetailedMatchFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "court_count",
                table: "Matches",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "district",
                table: "Matches",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "fee_variance",
                table: "Matches",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "female_fee",
                table: "Matches",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "female_skill_levels",
                table: "Matches",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "female_skill_notes",
                table: "Matches",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "gender_preference",
                table: "Matches",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "ALL");

            migrationBuilder.AddColumn<string>(
                name: "google_map_url",
                table: "Matches",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "male_fee",
                table: "Matches",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "male_skill_levels",
                table: "Matches",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "male_skill_notes",
                table: "Matches",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "province",
                table: "Matches",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "court_count",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "district",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "fee_variance",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "female_fee",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "female_skill_levels",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "female_skill_notes",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "gender_preference",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "google_map_url",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "male_fee",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "male_skill_levels",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "male_skill_notes",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "province",
                table: "Matches");
        }
    }
}
