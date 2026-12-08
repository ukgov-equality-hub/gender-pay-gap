using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace GenderPayGap.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddTableActionPlanTextReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ActionPlanTextReviews",
                columns: table => new
                {
                    ActionPlanTextReviewId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OrganisationId = table.Column<long>(type: "bigint", nullable: false),
                    ReportingYear = table.Column<int>(type: "integer", nullable: false),
                    ActionPlanId = table.Column<long>(type: "bigint", nullable: true),
                    DateCreated = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    TypeOfTextReviewed = table.Column<int>(type: "integer", nullable: false),
                    CriteriaReviewedAgainst = table.Column<int>(type: "integer", nullable: false),
                    TextToReview = table.Column<string>(type: "text", nullable: true),
                    Prompt = table.Column<string>(type: "text", nullable: true),
                    MetRequirements = table.Column<int>(type: "integer", nullable: false),
                    ReviewFeedback = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dbo.ActionPlanTextReviews", x => x.ActionPlanTextReviewId);
                    table.ForeignKey(
                        name: "FK_dbo.ActionPlanTextReviews_dbo.ActionPlans_ActionPlanId",
                        column: x => x.ActionPlanId,
                        principalTable: "ActionPlans",
                        principalColumn: "ActionPlanId",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_dbo.ActionPlanTextReviews_dbo.Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "OrganisationId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActionPlanTextReviews_ActionPlanId",
                table: "ActionPlanTextReviews",
                column: "ActionPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_ActionPlanTextReviews_OrganisationId",
                table: "ActionPlanTextReviews",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_ActionPlanTextReviews_OrganisationId_ReportingYear",
                table: "ActionPlanTextReviews",
                columns: new[] { "OrganisationId", "ReportingYear" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActionPlanTextReviews");
        }
    }
}
