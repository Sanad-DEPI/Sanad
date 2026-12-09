using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SANAD.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GuestDonationsAndNotificationPreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_NotificationOutbox_Channel",
                table: "NotificationOutbox");

            migrationBuilder.AlterColumn<Guid>(
                name: "DonorId",
                table: "Donations",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId",
                table: "Donations",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<string>(
                name: "GuestReceiptEmail",
                table: "Donations",
                type: "nvarchar(320)",
                maxLength: 320,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuestReceiptToken",
                table: "Donations",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "NotificationPreferences",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    EmailEnabled = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationPreferences", x => new { x.UserId, x.Type });
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_NotificationOutbox_Channel",
                table: "NotificationOutbox",
                sql: "[Channel] IN ('Email', 'SMS', 'InApp')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Donations_GuestOrDonor",
                table: "Donations",
                sql: "([DonorId] IS NULL AND [CategoryId] IS NULL AND [GuestReceiptEmail] IS NOT NULL AND [GuestReceiptToken] IS NOT NULL) OR ([DonorId] IS NOT NULL AND [GuestReceiptEmail] IS NULL AND [GuestReceiptToken] IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NotificationPreferences");

            migrationBuilder.DropCheckConstraint(
                name: "CK_NotificationOutbox_Channel",
                table: "NotificationOutbox");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Donations_GuestOrDonor",
                table: "Donations");

            migrationBuilder.DropColumn(
                name: "GuestReceiptEmail",
                table: "Donations");

            migrationBuilder.DropColumn(
                name: "GuestReceiptToken",
                table: "Donations");

            migrationBuilder.AlterColumn<Guid>(
                name: "DonorId",
                table: "Donations",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CategoryId",
                table: "Donations",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_NotificationOutbox_Channel",
                table: "NotificationOutbox",
                sql: "[Channel] IN ('Email', 'SMS')");
        }
    }
}
