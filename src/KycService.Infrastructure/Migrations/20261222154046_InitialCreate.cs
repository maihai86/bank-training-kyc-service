using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KycService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "aml_alerts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kyc_case_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    severity = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    resolution_note = table.Column<string>(type: "text", nullable: true),
                    raised_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    resolved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_aml_alerts", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "kyc_cases",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    risk_level = table.Column<string>(type: "text", nullable: true),
                    rejection_reason = table.Column<string>(type: "text", nullable: true),
                    initiated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    liveness_session_id = table.Column<string>(type: "text", nullable: true),
                    liveness_face_match_score = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: true),
                    liveness_is_passed = table.Column<bool>(type: "boolean", nullable: true),
                    liveness_completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    sanctions_is_match = table.Column<bool>(type: "boolean", nullable: true),
                    sanctions_matched_list = table.Column<string>(type: "text", nullable: true),
                    sanctions_matched_name = table.Column<string>(type: "text", nullable: true),
                    sanctions_match_score = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: true),
                    sanctions_screened_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kyc_cases", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "kyc_documents",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_type = table.Column<string>(type: "text", nullable: false),
                    file_ref = table.Column<string>(type: "text", nullable: false),
                    extracted_name = table.Column<string>(type: "text", nullable: false),
                    extracted_dob = table.Column<DateOnly>(type: "date", nullable: false),
                    extracted_id_number = table.Column<string>(type: "text", nullable: false),
                    extracted_nationality = table.Column<string>(type: "text", nullable: false),
                    ocr_confidence = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                    is_authentic = table.Column<bool>(type: "boolean", nullable: false),
                    submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    kyc_case_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kyc_documents", x => x.id);
                    table.ForeignKey(
                        name: "FK_kyc_documents_kyc_cases_kyc_case_id",
                        column: x => x.kyc_case_id,
                        principalTable: "kyc_cases",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_aml_alerts_kyc_case_id",
                table: "aml_alerts",
                column: "kyc_case_id");

            migrationBuilder.CreateIndex(
                name: "ix_aml_alerts_user_id",
                table: "aml_alerts",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_kyc_cases_user_id",
                table: "kyc_cases",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_kyc_documents_kyc_case_id",
                table: "kyc_documents",
                column: "kyc_case_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "aml_alerts");

            migrationBuilder.DropTable(
                name: "kyc_documents");

            migrationBuilder.DropTable(
                name: "kyc_cases");
        }
    }
}
