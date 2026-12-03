using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace GenderPayGap.Database.Migrations
{
    /// <inheritdoc />
    public partial class CustomActionsTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CustomActions",
                columns: table => new
                {
                    CustomActionId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ActionPlanId = table.Column<long>(type: "bigint", nullable: false),
                    OldStatus = table.Column<byte>(type: "smallint", nullable: true),
                    NewStatus = table.Column<byte>(type: "smallint", nullable: false),
                    Tag = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: true),
                    Description = table.Column<string>(type: "text", nullable: true),
                    SupportingText = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dbo.CustomActions", x => x.CustomActionId);
                    table.ForeignKey(
                        name: "FK_dbo.CustomActions_dbo.ActionPlans_ActionPlanId",
                        column: x => x.ActionPlanId,
                        principalTable: "ActionPlans",
                        principalColumn: "ActionPlanId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustomActionEvidences",
                columns: table => new
                {
                    CustomActionEvidenceId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CustomActionId = table.Column<long>(type: "bigint", nullable: false),
                    EvidenceType = table.Column<int>(type: "integer", nullable: false),
                    EvidenceTypeOther = table.Column<string>(type: "text", nullable: true),
                    LinkToEvidence = table.Column<string>(type: "text", nullable: true),
                    DescriptionOfResource = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dbo.CustomActionEvidences", x => x.CustomActionEvidenceId);
                    table.ForeignKey(
                        name: "FK_dbo.CustomActionEvidences_dbo.CustomActions_CustomActionId",
                        column: x => x.CustomActionId,
                        principalTable: "CustomActions",
                        principalColumn: "CustomActionId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CustomActionEvidences_CustomActionId",
                table: "CustomActionEvidences",
                column: "CustomActionId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomActions_ActionPlanId",
                table: "CustomActions",
                column: "ActionPlanId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomActions_NewStatus",
                table: "CustomActions",
                column: "NewStatus");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomActionEvidences");

            migrationBuilder.DropTable(
                name: "CustomActions");
        }
    }
}
