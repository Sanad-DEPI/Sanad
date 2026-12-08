using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SANAD.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditNotificationsReportsAuditorRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ScoreResults_PriorityBand",
                table: "ScoreResults");

            migrationBuilder.DropIndex(
                name: "IX_FamilyMembers_FamilyId",
                table: "FamilyMembers");

            migrationBuilder.DropIndex(
                name: "IX_FamilyMembers_NationalIdHash",
                table: "FamilyMembers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Donations_ConfirmedAt",
                table: "Donations");

            migrationBuilder.AddColumn<DateTime>(
                name: "ActivatedAt",
                table: "ScoringRuleSets",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ActivatedById",
                table: "ScoringRuleSets",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "ScoringRuleSets",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApprovedById",
                table: "ScoringRuleSets",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "BaseScoreThreshold",
                table: "ScoringRuleSets",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 50m);

            migrationBuilder.AddColumn<string>(
                name: "ReviewComments",
                table: "ScoringRuleSets",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewOutcome",
                table: "ScoringRuleSets",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewedAt",
                table: "ScoringRuleSets",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewedById",
                table: "ScoringRuleSets",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "WaitFactor",
                table: "ScoreResults",
                type: "decimal(5,4)",
                precision: 5,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,4)",
                oldPrecision: 5,
                oldScale: 4);

            migrationBuilder.AlterColumn<int>(
                name: "WaitDays",
                table: "ScoreResults",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<decimal>(
                name: "SocialScore",
                table: "ScoreResults",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "PriorityScore",
                table: "ScoreResults",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2);

            migrationBuilder.AlterColumn<string>(
                name: "PriorityBand",
                table: "ScoreResults",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<decimal>(
                name: "HealthScore",
                table: "ScoreResults",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "FinancialScore",
                table: "ScoreResults",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "EducationScore",
                table: "ScoreResults",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "BaseScore",
                table: "ScoreResults",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2);

            migrationBuilder.AddColumn<string>(
                name: "CalculatedById",
                table: "ScoreResults",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CalculationSource",
                table: "ScoreResults",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Automatic");

            migrationBuilder.AddColumn<string>(
                name: "EligibilityRecommendation",
                table: "ScoreResults",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EligibilityThreshold",
                table: "ScoreResults",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecalculationReason",
                table: "ScoreResults",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SubmissionCycleId",
                table: "ScoreResults",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "NationalIdHash",
                table: "FamilyMembers",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<string>(
                name: "NationalIdEnc",
                table: "FamilyMembers",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            migrationBuilder.AddColumn<bool>(
                name: "IsHouseholdHead",
                table: "FamilyMembers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "FamilyMemberId",
                table: "Documents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReplacesDocumentId",
                table: "Documents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "NeedsHousingProof",
                table: "CaseSurveys",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "NeedsIncomeProof",
                table: "CaseSurveys",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "NeedsMedicalProof",
                table: "CaseSurveys",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "CurrentSubmissionCycleId",
                table: "Cases",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EligibilityRecommendation",
                table: "CaseApprovals",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ScoreResultId",
                table: "CaseApprovals",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SubmissionCycleId",
                table: "CaseApprovals",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AllocationReleases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AllocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ReferenceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ReleasedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AllocationReleases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AllocationReleases_DonationAllocations_AllocationId",
                        column: x => x.AllocationId,
                        principalTable: "DonationAllocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Action = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntityName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    OldValue = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    NewValue = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    At = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuditLogs_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // AUDITLOG is append-only in the database, not only in application code.
            migrationBuilder.Sql(@"
CREATE TRIGGER [dbo].[TR_AuditLogs_AppendOnly]
ON [dbo].[AuditLogs]
AFTER UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 51000, 'AuditLogs is append-only; UPDATE and DELETE operations are prohibited.', 1;
END;");

            migrationBuilder.CreateTable(
                name: "DonationRefundResolutions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DonationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ConfirmedRefunded = table.Column<bool>(type: "bit", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DonationRefundResolutions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DonationRefundResolutions_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DonationRefundResolutions_Donations_DonationId",
                        column: x => x.DonationId,
                        principalTable: "Donations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NotificationOutbox",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    DonationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PayoutId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SpecificNeedId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Channel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Queued"),
                    Attempts = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReadAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FailureReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    LastAttemptAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NextAttemptAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationOutbox", x => x.Id);
                    table.CheckConstraint("CK_NotificationOutbox_Attempts", "[Attempts] >= 0");
                    table.CheckConstraint("CK_NotificationOutbox_Channel", "[Channel] IN ('Email', 'SMS')");
                    table.CheckConstraint("CK_NotificationOutbox_Status", "[Status] IN ('Queued', 'Sent', 'Failed')");
                    table.CheckConstraint("CK_NotificationOutbox_Type", "[Type] IN ('DonationImpact', 'PayoutImpact', 'CaseStatus', 'SpecificNeedCovered', 'MonthlyReminder')");
                    table.CheckConstraint("CK_NotificationOutbox_TypeReferences", "([Type] = 'DonationImpact' AND [DonationId] IS NOT NULL AND [PayoutId] IS NULL AND [CaseId] IS NULL AND [SpecificNeedId] IS NULL) OR\r\n([Type] = 'PayoutImpact' AND [PayoutId] IS NOT NULL AND [DonationId] IS NULL AND [CaseId] IS NULL AND [SpecificNeedId] IS NULL) OR\r\n([Type] = 'CaseStatus' AND [CaseId] IS NOT NULL AND [DonationId] IS NULL AND [PayoutId] IS NULL AND [SpecificNeedId] IS NULL) OR\r\n([Type] = 'SpecificNeedCovered' AND [SpecificNeedId] IS NOT NULL AND [DonationId] IS NULL AND [PayoutId] IS NULL AND [CaseId] IS NULL) OR\r\n([Type] = 'MonthlyReminder' AND [DonationId] IS NULL AND [PayoutId] IS NULL AND [CaseId] IS NULL AND [SpecificNeedId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_NotificationOutbox_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotificationOutbox_Cases_CaseId",
                        column: x => x.CaseId,
                        principalTable: "Cases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotificationOutbox_SpecificNeeds_SpecificNeedId",
                        column: x => x.SpecificNeedId,
                        principalTable: "SpecificNeeds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PayoutAllocationSources",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayoutId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AllocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayoutAllocationSources", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PayoutAllocationSources_DonationAllocations_AllocationId",
                        column: x => x.AllocationId,
                        principalTable: "DonationAllocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayoutAllocationSources_Payouts_PayoutId",
                        column: x => x.PayoutId,
                        principalTable: "Payouts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PayoutCancellations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PayoutId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CancelledAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PayoutCancellations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PayoutCancellations_AspNetUsers_ActorId",
                        column: x => x.ActorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PayoutCancellations_Payouts_PayoutId",
                        column: x => x.PayoutId,
                        principalTable: "Payouts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Reports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GeneratedById = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ReportType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PeriodStart = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodEnd = table.Column<DateOnly>(type: "date", nullable: false),
                    FilePath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    FileHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeletedById = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reports", x => x.Id);
                    table.CheckConstraint("CK_Reports_Period", "[PeriodEnd] >= [PeriodStart]");
                    table.CheckConstraint("CK_Reports_SoftDelete", "([IsDeleted] = 1 AND [DeletedAt] IS NOT NULL) OR ([IsDeleted] = 0 AND [DeletedAt] IS NULL)");
                    table.ForeignKey(
                        name: "FK_Reports_AspNetUsers_DeletedById",
                        column: x => x.DeletedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reports_AspNetUsers_GeneratedById",
                        column: x => x.GeneratedById,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SpecificNeedPurchases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NeedId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    RequestedById = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    RequestedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PurchasedById = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    PurchasedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpecificNeedPurchases", x => x.Id);
                    table.CheckConstraint("CK_SpecificNeedPurchases_Status", "[Status] IN ('Requested', 'Purchased', 'Cancelled')");
                    table.ForeignKey(
                        name: "FK_SpecificNeedPurchases_Cases_CaseId",
                        column: x => x.CaseId,
                        principalTable: "Cases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SpecificNeedPurchases_SpecificNeeds_NeedId",
                        column: x => x.NeedId,
                        principalTable: "SpecificNeeds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AllocationConsumptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AllocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    PayoutId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SpecificNeedPurchaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ConsumedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AllocationConsumptions", x => x.Id);
                    table.CheckConstraint("CK_AllocationConsumptions_Target", "([Type] = 'Payout' AND [PayoutId] IS NOT NULL AND [SpecificNeedPurchaseId] IS NULL) OR ([Type] = 'SpecificNeedPurchase' AND [SpecificNeedPurchaseId] IS NOT NULL AND [PayoutId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_AllocationConsumptions_DonationAllocations_AllocationId",
                        column: x => x.AllocationId,
                        principalTable: "DonationAllocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AllocationConsumptions_Payouts_PayoutId",
                        column: x => x.PayoutId,
                        principalTable: "Payouts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AllocationConsumptions_SpecificNeedPurchases_SpecificNeedPurchaseId",
                        column: x => x.SpecificNeedPurchaseId,
                        principalTable: "SpecificNeedPurchases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SpecificNeedPurchaseSources",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PurchaseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AllocationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpecificNeedPurchaseSources", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SpecificNeedPurchaseSources_DonationAllocations_AllocationId",
                        column: x => x.AllocationId,
                        principalTable: "DonationAllocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SpecificNeedPurchaseSources_SpecificNeedPurchases_PurchaseId",
                        column: x => x.PurchaseId,
                        principalTable: "SpecificNeedPurchases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ScoringRuleSets_ActivatedById",
                table: "ScoringRuleSets",
                column: "ActivatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ScoringRuleSets_ApprovedById",
                table: "ScoringRuleSets",
                column: "ApprovedById");

            migrationBuilder.CreateIndex(
                name: "IX_ScoringRuleSets_ReviewedById",
                table: "ScoringRuleSets",
                column: "ReviewedById");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ScoringRuleSets_BaseScoreThreshold",
                table: "ScoringRuleSets",
                sql: "[BaseScoreThreshold] >= 0 AND [BaseScoreThreshold] <= 100");

            migrationBuilder.CreateIndex(
                name: "IX_ScoreResults_CalculatedById",
                table: "ScoreResults",
                column: "CalculatedById");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ScoreResults_CalculationSource",
                table: "ScoreResults",
                sql: "[CalculationSource] IN ('Automatic', 'Manual')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ScoreResults_EligibilityRecommendation",
                table: "ScoreResults",
                sql: "[EligibilityRecommendation] IS NULL OR [EligibilityRecommendation] IN ('RecommendedEligible', 'RecommendedNotEligible', 'RequiresReview')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ScoreResults_EligibilityThreshold",
                table: "ScoreResults",
                sql: "([EligibilityRecommendation] IS NULL AND [EligibilityThreshold] IS NULL) OR ([EligibilityRecommendation] IS NOT NULL AND [EligibilityThreshold] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ScoreResults_ManualRecalculation",
                table: "ScoreResults",
                sql: "([CalculationSource] = 'Manual' AND [CalculatedById] IS NOT NULL AND [RecalculationReason] IS NOT NULL AND LEN([RecalculationReason]) > 0) OR ([CalculationSource] = 'Automatic' AND [CalculatedById] IS NULL AND [RecalculationReason] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ScoreResults_PriorityBand",
                table: "ScoreResults",
                sql: "[PriorityBand] IS NULL OR [PriorityBand] IN ('Critical', 'High', 'Medium', 'Low')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payouts_Status",
                table: "Payouts",
                sql: "[Status] IN ('Requested', 'Authorized', 'AuditApproved', 'Returned', 'Executed', 'Failed', 'Cancelled')");

            migrationBuilder.CreateIndex(
                name: "IX_FamilyMembers_FamilyId",
                table: "FamilyMembers",
                column: "FamilyId",
                unique: true,
                filter: "[IsHouseholdHead] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_FamilyMembers_NationalIdHash",
                table: "FamilyMembers",
                column: "NationalIdHash",
                unique: true,
                filter: "[NationalIdHash] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Donations_ConfirmedAt",
                table: "Donations",
                sql: "([Status] IN ('Pending', 'Failed') AND [ConfirmedAt] IS NULL) OR ([Status] IN ('Succeeded', 'Refunded', 'RefundPending', 'RefundReview') AND [ConfirmedAt] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_CaseId_Type_FamilyMemberId_UploadedAt",
                table: "Documents",
                columns: new[] { "CaseId", "Type", "FamilyMemberId", "UploadedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Documents_FamilyMemberId",
                table: "Documents",
                column: "FamilyMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_ReplacesDocumentId",
                table: "Documents",
                column: "ReplacesDocumentId",
                unique: true,
                filter: "[ReplacesDocumentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CaseApprovals_CaseId_SubmissionCycleId_Step",
                table: "CaseApprovals",
                columns: new[] { "CaseId", "SubmissionCycleId", "Step" },
                unique: true,
                filter: "[SubmissionCycleId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CaseApprovals_ScoreResultId",
                table: "CaseApprovals",
                column: "ScoreResultId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CaseApprovals_EligibilityEvidence",
                table: "CaseApprovals",
                sql: "([ScoreResultId] IS NULL AND [EligibilityRecommendation] IS NULL) OR ([Step] = 'Eligibility' AND [ScoreResultId] IS NOT NULL AND [EligibilityRecommendation] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CaseApprovals_EligibilityRecommendation",
                table: "CaseApprovals",
                sql: "[EligibilityRecommendation] IS NULL OR [EligibilityRecommendation] IN ('RecommendedEligible', 'RecommendedNotEligible', 'RequiresReview')");

            migrationBuilder.CreateIndex(
                name: "IX_AllocationConsumptions_AllocationId",
                table: "AllocationConsumptions",
                column: "AllocationId");

            migrationBuilder.CreateIndex(
                name: "IX_AllocationConsumptions_PayoutId_AllocationId",
                table: "AllocationConsumptions",
                columns: new[] { "PayoutId", "AllocationId" },
                unique: true,
                filter: "[PayoutId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AllocationConsumptions_SpecificNeedPurchaseId_AllocationId",
                table: "AllocationConsumptions",
                columns: new[] { "SpecificNeedPurchaseId", "AllocationId" },
                unique: true,
                filter: "[SpecificNeedPurchaseId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AllocationReleases_AllocationId_Reason_ReferenceId",
                table: "AllocationReleases",
                columns: new[] { "AllocationId", "Reason", "ReferenceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_At",
                table: "AuditLogs",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_EntityName_EntityId_At",
                table: "AuditLogs",
                columns: new[] { "EntityName", "EntityId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_UserId",
                table: "AuditLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_DonationRefundResolutions_ActorId",
                table: "DonationRefundResolutions",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_DonationRefundResolutions_DonationId_ResolvedAt",
                table: "DonationRefundResolutions",
                columns: new[] { "DonationId", "ResolvedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationOutbox_CaseId",
                table: "NotificationOutbox",
                column: "CaseId");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationOutbox_SpecificNeedId",
                table: "NotificationOutbox",
                column: "SpecificNeedId");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationOutbox_Status_NextAttemptAt",
                table: "NotificationOutbox",
                columns: new[] { "Status", "NextAttemptAt" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationOutbox_UserId_CreatedAt",
                table: "NotificationOutbox",
                columns: new[] { "UserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationOutbox_UserId_ReadAt",
                table: "NotificationOutbox",
                columns: new[] { "UserId", "ReadAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PayoutAllocationSources_AllocationId",
                table: "PayoutAllocationSources",
                column: "AllocationId");

            migrationBuilder.CreateIndex(
                name: "IX_PayoutAllocationSources_PayoutId_AllocationId",
                table: "PayoutAllocationSources",
                columns: new[] { "PayoutId", "AllocationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PayoutCancellations_ActorId",
                table: "PayoutCancellations",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_PayoutCancellations_PayoutId",
                table: "PayoutCancellations",
                column: "PayoutId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reports_DeletedById",
                table: "Reports",
                column: "DeletedById");

            migrationBuilder.CreateIndex(
                name: "IX_Reports_GeneratedById",
                table: "Reports",
                column: "GeneratedById");

            migrationBuilder.CreateIndex(
                name: "IX_Reports_ReportType_CreatedAt",
                table: "Reports",
                columns: new[] { "ReportType", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SpecificNeedPurchases_CaseId_NeedId",
                table: "SpecificNeedPurchases",
                columns: new[] { "CaseId", "NeedId" });

            migrationBuilder.CreateIndex(
                name: "IX_SpecificNeedPurchases_NeedId",
                table: "SpecificNeedPurchases",
                column: "NeedId");

            migrationBuilder.CreateIndex(
                name: "IX_SpecificNeedPurchaseSources_AllocationId",
                table: "SpecificNeedPurchaseSources",
                column: "AllocationId");

            migrationBuilder.CreateIndex(
                name: "IX_SpecificNeedPurchaseSources_PurchaseId_AllocationId",
                table: "SpecificNeedPurchaseSources",
                columns: new[] { "PurchaseId", "AllocationId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CaseApprovals_ScoreResults_ScoreResultId",
                table: "CaseApprovals",
                column: "ScoreResultId",
                principalTable: "ScoreResults",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_Documents_ReplacesDocumentId",
                table: "Documents",
                column: "ReplacesDocumentId",
                principalTable: "Documents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Documents_FamilyMembers_FamilyMemberId",
                table: "Documents",
                column: "FamilyMemberId",
                principalTable: "FamilyMembers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ScoreResults_AspNetUsers_CalculatedById",
                table: "ScoreResults",
                column: "CalculatedById",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ScoringRuleSets_AspNetUsers_ActivatedById",
                table: "ScoringRuleSets",
                column: "ActivatedById",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ScoringRuleSets_AspNetUsers_ApprovedById",
                table: "ScoringRuleSets",
                column: "ApprovedById",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ScoringRuleSets_AspNetUsers_ReviewedById",
                table: "ScoringRuleSets",
                column: "ReviewedById",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF OBJECT_ID('[dbo].[TR_AuditLogs_AppendOnly]', 'TR') IS NOT NULL DROP TRIGGER [dbo].[TR_AuditLogs_AppendOnly];");

            migrationBuilder.DropForeignKey(
                name: "FK_CaseApprovals_ScoreResults_ScoreResultId",
                table: "CaseApprovals");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_Documents_ReplacesDocumentId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_Documents_FamilyMembers_FamilyMemberId",
                table: "Documents");

            migrationBuilder.DropForeignKey(
                name: "FK_ScoreResults_AspNetUsers_CalculatedById",
                table: "ScoreResults");

            migrationBuilder.DropForeignKey(
                name: "FK_ScoringRuleSets_AspNetUsers_ActivatedById",
                table: "ScoringRuleSets");

            migrationBuilder.DropForeignKey(
                name: "FK_ScoringRuleSets_AspNetUsers_ApprovedById",
                table: "ScoringRuleSets");

            migrationBuilder.DropForeignKey(
                name: "FK_ScoringRuleSets_AspNetUsers_ReviewedById",
                table: "ScoringRuleSets");

            migrationBuilder.DropTable(
                name: "AllocationConsumptions");

            migrationBuilder.DropTable(
                name: "AllocationReleases");

            migrationBuilder.DropTable(
                name: "AuditLogs");

            migrationBuilder.DropTable(
                name: "DonationRefundResolutions");

            migrationBuilder.DropTable(
                name: "NotificationOutbox");

            migrationBuilder.DropTable(
                name: "PayoutAllocationSources");

            migrationBuilder.DropTable(
                name: "PayoutCancellations");

            migrationBuilder.DropTable(
                name: "Reports");

            migrationBuilder.DropTable(
                name: "SpecificNeedPurchaseSources");

            migrationBuilder.DropTable(
                name: "SpecificNeedPurchases");

            migrationBuilder.DropIndex(
                name: "IX_ScoringRuleSets_ActivatedById",
                table: "ScoringRuleSets");

            migrationBuilder.DropIndex(
                name: "IX_ScoringRuleSets_ApprovedById",
                table: "ScoringRuleSets");

            migrationBuilder.DropIndex(
                name: "IX_ScoringRuleSets_ReviewedById",
                table: "ScoringRuleSets");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ScoringRuleSets_BaseScoreThreshold",
                table: "ScoringRuleSets");

            migrationBuilder.DropIndex(
                name: "IX_ScoreResults_CalculatedById",
                table: "ScoreResults");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ScoreResults_CalculationSource",
                table: "ScoreResults");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ScoreResults_EligibilityRecommendation",
                table: "ScoreResults");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ScoreResults_EligibilityThreshold",
                table: "ScoreResults");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ScoreResults_ManualRecalculation",
                table: "ScoreResults");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ScoreResults_PriorityBand",
                table: "ScoreResults");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payouts_Status",
                table: "Payouts");

            migrationBuilder.DropIndex(
                name: "IX_FamilyMembers_FamilyId",
                table: "FamilyMembers");

            migrationBuilder.DropIndex(
                name: "IX_FamilyMembers_NationalIdHash",
                table: "FamilyMembers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Donations_ConfirmedAt",
                table: "Donations");

            migrationBuilder.DropIndex(
                name: "IX_Documents_CaseId_Type_FamilyMemberId_UploadedAt",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_FamilyMemberId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_Documents_ReplacesDocumentId",
                table: "Documents");

            migrationBuilder.DropIndex(
                name: "IX_CaseApprovals_CaseId_SubmissionCycleId_Step",
                table: "CaseApprovals");

            migrationBuilder.DropIndex(
                name: "IX_CaseApprovals_ScoreResultId",
                table: "CaseApprovals");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CaseApprovals_EligibilityEvidence",
                table: "CaseApprovals");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CaseApprovals_EligibilityRecommendation",
                table: "CaseApprovals");

            migrationBuilder.DropColumn(
                name: "ActivatedAt",
                table: "ScoringRuleSets");

            migrationBuilder.DropColumn(
                name: "ActivatedById",
                table: "ScoringRuleSets");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "ScoringRuleSets");

            migrationBuilder.DropColumn(
                name: "ApprovedById",
                table: "ScoringRuleSets");

            migrationBuilder.DropColumn(
                name: "BaseScoreThreshold",
                table: "ScoringRuleSets");

            migrationBuilder.DropColumn(
                name: "ReviewComments",
                table: "ScoringRuleSets");

            migrationBuilder.DropColumn(
                name: "ReviewOutcome",
                table: "ScoringRuleSets");

            migrationBuilder.DropColumn(
                name: "ReviewedAt",
                table: "ScoringRuleSets");

            migrationBuilder.DropColumn(
                name: "ReviewedById",
                table: "ScoringRuleSets");

            migrationBuilder.DropColumn(
                name: "CalculatedById",
                table: "ScoreResults");

            migrationBuilder.DropColumn(
                name: "CalculationSource",
                table: "ScoreResults");

            migrationBuilder.DropColumn(
                name: "EligibilityRecommendation",
                table: "ScoreResults");

            migrationBuilder.DropColumn(
                name: "EligibilityThreshold",
                table: "ScoreResults");

            migrationBuilder.DropColumn(
                name: "RecalculationReason",
                table: "ScoreResults");

            migrationBuilder.DropColumn(
                name: "SubmissionCycleId",
                table: "ScoreResults");

            migrationBuilder.DropColumn(
                name: "IsHouseholdHead",
                table: "FamilyMembers");

            migrationBuilder.DropColumn(
                name: "FamilyMemberId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "ReplacesDocumentId",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "NeedsHousingProof",
                table: "CaseSurveys");

            migrationBuilder.DropColumn(
                name: "NeedsIncomeProof",
                table: "CaseSurveys");

            migrationBuilder.DropColumn(
                name: "NeedsMedicalProof",
                table: "CaseSurveys");

            migrationBuilder.DropColumn(
                name: "CurrentSubmissionCycleId",
                table: "Cases");

            migrationBuilder.DropColumn(
                name: "EligibilityRecommendation",
                table: "CaseApprovals");

            migrationBuilder.DropColumn(
                name: "ScoreResultId",
                table: "CaseApprovals");

            migrationBuilder.DropColumn(
                name: "SubmissionCycleId",
                table: "CaseApprovals");

            migrationBuilder.AlterColumn<decimal>(
                name: "WaitFactor",
                table: "ScoreResults",
                type: "decimal(5,4)",
                precision: 5,
                scale: 4,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,4)",
                oldPrecision: 5,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "WaitDays",
                table: "ScoreResults",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "SocialScore",
                table: "ScoreResults",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "PriorityScore",
                table: "ScoreResults",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PriorityBand",
                table: "ScoreResults",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "HealthScore",
                table: "ScoreResults",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "FinancialScore",
                table: "ScoreResults",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "EducationScore",
                table: "ScoreResults",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "BaseScore",
                table: "ScoreResults",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "NationalIdHash",
                table: "FamilyMembers",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(128)",
                oldMaxLength: 128,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "NationalIdEnc",
                table: "FamilyMembers",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ScoreResults_PriorityBand",
                table: "ScoreResults",
                sql: "[PriorityBand] IN ('Critical', 'High', 'Medium', 'Low')");

            migrationBuilder.CreateIndex(
                name: "IX_FamilyMembers_FamilyId",
                table: "FamilyMembers",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_FamilyMembers_NationalIdHash",
                table: "FamilyMembers",
                column: "NationalIdHash",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Donations_ConfirmedAt",
                table: "Donations",
                sql: "([Status] IN ('Pending', 'Failed') AND [ConfirmedAt] IS NULL) OR ([Status] IN ('Succeeded', 'Refunded') AND [ConfirmedAt] IS NOT NULL)");
        }
    }
}
