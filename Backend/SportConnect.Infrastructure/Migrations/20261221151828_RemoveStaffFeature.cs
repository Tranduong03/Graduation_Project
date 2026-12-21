using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportConnect.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveStaffFeature : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StaffVenuePermissions");

            migrationBuilder.Sql(@"
DELETE FROM [User_Role]
WHERE [role_id] IN (SELECT [id] FROM [Roles] WHERE [role_name] = 'Staff');

DELETE FROM [Roles]
WHERE [role_name] = 'Staff';
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StaffVenuePermissions",
                columns: table => new
                {
                    StaffUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VenueId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Permission = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    GrantedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GrantedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffVenuePermissions", x => new { x.StaffUserId, x.VenueId, x.Permission });
                    table.ForeignKey(
                        name: "FK_StaffVenuePermissions_Users_GrantedBy",
                        column: x => x.GrantedBy,
                        principalTable: "Users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffVenuePermissions_Users_StaffUserId",
                        column: x => x.StaffUserId,
                        principalTable: "Users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffVenuePermissions_Venues_VenueId",
                        column: x => x.VenueId,
                        principalTable: "Venues",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StaffVenuePermissions_GrantedBy",
                table: "StaffVenuePermissions",
                column: "GrantedBy");

            migrationBuilder.CreateIndex(
                name: "IX_StaffVenuePermissions_VenueId",
                table: "StaffVenuePermissions",
                column: "VenueId");
        }
    }
}
