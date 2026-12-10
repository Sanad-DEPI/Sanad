using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SANAD.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDonationCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "DonationCategories",
                columns: new[] { "Id", "IsActive", "Name" },
                values: new object[,]
                {
                    { new Guid("a1b2c3d4-0004-4000-8000-000000000004"), true, "Food" },
                    { new Guid("a1b2c3d4-0005-4000-8000-000000000005"), true, "Clothing" },
                    { new Guid("a1b2c3d4-0006-4000-8000-000000000006"), true, "Housing" },
                    { new Guid("a1b2c3d4-0007-4000-8000-000000000007"), true, "EmergencyRelief" },
                    { new Guid("a1b2c3d4-0008-4000-8000-000000000008"), true, "OrphanSupport" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "DonationCategories",
                keyColumn: "Id",
                keyValue: new Guid("a1b2c3d4-0004-4000-8000-000000000004"));

            migrationBuilder.DeleteData(
                table: "DonationCategories",
                keyColumn: "Id",
                keyValue: new Guid("a1b2c3d4-0005-4000-8000-000000000005"));

            migrationBuilder.DeleteData(
                table: "DonationCategories",
                keyColumn: "Id",
                keyValue: new Guid("a1b2c3d4-0006-4000-8000-000000000006"));

            migrationBuilder.DeleteData(
                table: "DonationCategories",
                keyColumn: "Id",
                keyValue: new Guid("a1b2c3d4-0007-4000-8000-000000000007"));

            migrationBuilder.DeleteData(
                table: "DonationCategories",
                keyColumn: "Id",
                keyValue: new Guid("a1b2c3d4-0008-4000-8000-000000000008"));
        }
    }
}
