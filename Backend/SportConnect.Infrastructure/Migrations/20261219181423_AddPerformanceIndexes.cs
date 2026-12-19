using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportConnect.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notifications_UserId",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_booker_id",
                table: "Bookings");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_court_id",
                table: "Bookings");

            migrationBuilder.CreateIndex(
                name: "IX_Venues_status",
                table: "Venues",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_IsRead",
                table: "Notifications",
                columns: new[] { "UserId", "IsRead" });

            migrationBuilder.CreateIndex(
                name: "IX_Matches_status_created_at",
                table: "Matches",
                columns: new[] { "status", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_booker_id_start_time",
                table: "Bookings",
                columns: new[] { "booker_id", "start_time" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_court_id_start_time_end_time",
                table: "Bookings",
                columns: new[] { "court_id", "start_time", "end_time" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Venues_status",
                table: "Venues");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_UserId_IsRead",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_Matches_status_created_at",
                table: "Matches");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_booker_id_start_time",
                table: "Bookings");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_court_id_start_time_end_time",
                table: "Bookings");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId",
                table: "Notifications",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_booker_id",
                table: "Bookings",
                column: "booker_id");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_court_id",
                table: "Bookings",
                column: "court_id");
        }
    }
}
