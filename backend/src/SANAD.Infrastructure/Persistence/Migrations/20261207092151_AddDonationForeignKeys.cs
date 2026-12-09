using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SANAD.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDonationForeignKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddForeignKey(
                name: "FK_DonationAllocations_Donations_DonationId",
                table: "DonationAllocations",
                column: "DonationId",
                principalTable: "Donations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LedgerEntries_Donations_DonationId",
                table: "LedgerEntries",
                column: "DonationId",
                principalTable: "Donations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DonationAllocations_Donations_DonationId",
                table: "DonationAllocations");

            migrationBuilder.DropForeignKey(
                name: "FK_LedgerEntries_Donations_DonationId",
                table: "LedgerEntries");
        }
    }
}
