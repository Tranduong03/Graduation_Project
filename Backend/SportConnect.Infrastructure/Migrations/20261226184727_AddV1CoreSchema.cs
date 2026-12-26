using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportConnect.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddV1CoreSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "allow_online_booking",
                table: "Venues",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "metadata_json",
                table: "Venues",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "reviewed_at",
                table: "Venues",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "reviewed_by_admin_id",
                table: "Venues",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "suspend_reason",
                table: "Venues",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "suspended_at",
                table: "Venues",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "suspended_by_admin_id",
                table: "Venues",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "zalo_contact",
                table: "Venues",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "completed_matches_count",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "experience_months",
                table: "Users",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "gender",
                table: "Users",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "self_rated_score",
                table: "Users",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "reviewed_at",
                table: "OwnerProfiles",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "reviewed_by_admin_id",
                table: "OwnerProfiles",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BookerId",
                table: "MonthlyContracts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetadataJson",
                table: "MonthlyContracts",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Note",
                table: "MonthlyContracts",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SelectedDatesJson",
                table: "MonthlyContracts",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "approval_criteria_json",
                table: "Matches",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "approval_mode",
                table: "Matches",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "MANUAL");

            migrationBuilder.AddColumn<string>(
                name: "detached_from_booking_reason",
                table: "Matches",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "metadata_json",
                table: "Matches",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "show_player_count",
                table: "Matches",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "auto_approval_notes",
                table: "Match_Players",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "booker_id",
                table: "Bookings",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<string>(
                name: "cancel_reason",
                table: "Bookings",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "cancelled_at",
                table: "Bookings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "cancelled_by_user_id",
                table: "Bookings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "created_by_owner_id",
                table: "Bookings",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "customer_name",
                table: "Bookings",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "customer_phone",
                table: "Bookings",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "metadata_json",
                table: "Bookings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "note",
                table: "Bookings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CourtBlocks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VenueId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourtId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StartTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BlockType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "MAINTENANCE"),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedByOwnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourtBlocks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourtBlocks_Courts_CourtId",
                        column: x => x.CourtId,
                        principalTable: "Courts",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_CourtBlocks_Venues_VenueId",
                        column: x => x.VenueId,
                        principalTable: "Venues",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "VenueReports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReporterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VenueId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BookingId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Category = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EvidenceUrlsJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "OPEN"),
                    AdminNote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ResolvedByAdminId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETDATE()"),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VenueReports", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VenueReports_Bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "Bookings",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_VenueReports_Matches_MatchId",
                        column: x => x.MatchId,
                        principalTable: "Matches",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_VenueReports_Users_ReporterId",
                        column: x => x.ReporterId,
                        principalTable: "Users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VenueReports_Venues_VenueId",
                        column: x => x.VenueId,
                        principalTable: "Venues",
                        principalColumn: "id");
                });

            migrationBuilder.Sql("UPDATE Users SET phone = NULL WHERE phone IS NOT NULL AND LTRIM(RTRIM(phone)) = '';");

            migrationBuilder.CreateIndex(
                name: "UX_Users_phone",
                table: "Users",
                column: "phone",
                unique: true,
                filter: "[phone] IS NOT NULL AND [phone] <> ''");

            migrationBuilder.CreateIndex(
                name: "IX_MonthlyContracts_customer_phone",
                table: "MonthlyContracts",
                column: "CustomerPhone");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_customer_phone",
                table: "Bookings",
                column: "customer_phone");

            migrationBuilder.CreateIndex(
                name: "IX_CourtBlocks_CourtId",
                table: "CourtBlocks",
                column: "CourtId");

            migrationBuilder.CreateIndex(
                name: "IX_CourtBlocks_venue_id_start_end",
                table: "CourtBlocks",
                columns: new[] { "VenueId", "StartTime", "EndTime" });

            migrationBuilder.CreateIndex(
                name: "IX_VenueReports_BookingId",
                table: "VenueReports",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_VenueReports_MatchId",
                table: "VenueReports",
                column: "MatchId");

            migrationBuilder.CreateIndex(
                name: "IX_VenueReports_ReporterId",
                table: "VenueReports",
                column: "ReporterId");

            migrationBuilder.CreateIndex(
                name: "IX_VenueReports_status_created_at",
                table: "VenueReports",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_VenueReports_VenueId",
                table: "VenueReports",
                column: "VenueId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CourtBlocks");

            migrationBuilder.DropTable(
                name: "VenueReports");

            migrationBuilder.DropIndex(
                name: "UX_Users_phone",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_MonthlyContracts_customer_phone",
                table: "MonthlyContracts");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_customer_phone",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "allow_online_booking",
                table: "Venues");

            migrationBuilder.DropColumn(
                name: "metadata_json",
                table: "Venues");

            migrationBuilder.DropColumn(
                name: "reviewed_at",
                table: "Venues");

            migrationBuilder.DropColumn(
                name: "reviewed_by_admin_id",
                table: "Venues");

            migrationBuilder.DropColumn(
                name: "suspend_reason",
                table: "Venues");

            migrationBuilder.DropColumn(
                name: "suspended_at",
                table: "Venues");

            migrationBuilder.DropColumn(
                name: "suspended_by_admin_id",
                table: "Venues");

            migrationBuilder.DropColumn(
                name: "zalo_contact",
                table: "Venues");

            migrationBuilder.DropColumn(
                name: "completed_matches_count",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "experience_months",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "gender",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "self_rated_score",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "reviewed_at",
                table: "OwnerProfiles");

            migrationBuilder.DropColumn(
                name: "reviewed_by_admin_id",
                table: "OwnerProfiles");

            migrationBuilder.DropColumn(
                name: "BookerId",
                table: "MonthlyContracts");

            migrationBuilder.DropColumn(
                name: "MetadataJson",
                table: "MonthlyContracts");

            migrationBuilder.DropColumn(
                name: "Note",
                table: "MonthlyContracts");

            migrationBuilder.DropColumn(
                name: "SelectedDatesJson",
                table: "MonthlyContracts");

            migrationBuilder.DropColumn(
                name: "approval_criteria_json",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "approval_mode",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "detached_from_booking_reason",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "metadata_json",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "show_player_count",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "auto_approval_notes",
                table: "Match_Players");

            migrationBuilder.DropColumn(
                name: "cancel_reason",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "cancelled_at",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "cancelled_by_user_id",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "created_by_owner_id",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "customer_name",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "customer_phone",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "metadata_json",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "note",
                table: "Bookings");

            migrationBuilder.AlterColumn<Guid>(
                name: "booker_id",
                table: "Bookings",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);
        }
    }
}
