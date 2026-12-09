using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SANAD.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IntegrateBusinessEventsAndReconciliation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReconciliationReason",
                table: "Payouts",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReconciliationRequiredAt",
                table: "Payouts",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresReconciliation",
                table: "Payouts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "PaymentWebhookEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Gateway = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    GatewayRef = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PayloadHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ReceivedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentWebhookEvents", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentWebhookEvents_Gateway_GatewayRef_PayloadHash",
                table: "PaymentWebhookEvents",
                columns: new[] { "Gateway", "GatewayRef", "PayloadHash" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PaymentWebhookEvents");

            migrationBuilder.DropColumn(
                name: "ReconciliationReason",
                table: "Payouts");

            migrationBuilder.DropColumn(
                name: "ReconciliationRequiredAt",
                table: "Payouts");

            migrationBuilder.DropColumn(
                name: "RequiresReconciliation",
                table: "Payouts");
        }
    }
}
