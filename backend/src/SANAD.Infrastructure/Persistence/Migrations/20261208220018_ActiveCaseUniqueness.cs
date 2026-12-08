using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SANAD.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ActiveCaseUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Cases_FamilyId",
                table: "Cases");

            migrationBuilder.CreateIndex(
                name: "IX_Cases_FamilyId_ActiveUnique",
                table: "Cases",
                column: "FamilyId",
                unique: true,
                filter: "[Status] IN ('Draft', 'PendingReview', 'Verified', 'Rejected', 'Paused')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Cases_FamilyId_ActiveUnique",
                table: "Cases");

            migrationBuilder.CreateIndex(
                name: "IX_Cases_FamilyId",
                table: "Cases",
                column: "FamilyId");
        }
    }
}
