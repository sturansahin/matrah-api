using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Matrah.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InvoiceVariantsAndTemplates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Kind",
                table: "Invoices",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "OriginalInvoiceId",
                table: "Invoices",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "OriginalInvoiceIssueDate",
                table: "Invoices",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OriginalInvoiceNumber",
                table: "Invoices",
                type: "varchar(16)",
                unicode: false,
                maxLength: 16,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Profile",
                table: "Invoices",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "ReturnFinalized",
                table: "Invoices",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "VatTreatmentCode",
                table: "Invoices",
                type: "varchar(10)",
                unicode: false,
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "WithheldVatAmount",
                table: "Invoices",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "WithholdingPercent",
                table: "Invoices",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "XsltTemplates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Heading = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Iban = table.Column<string>(type: "varchar(26)", unicode: false, maxLength: 26, nullable: true),
                    LogoBase64 = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Stylesheet = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_XsltTemplates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_XsltTemplates_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_CompanyId_OriginalInvoiceId",
                table: "Invoices",
                columns: new[] { "CompanyId", "OriginalInvoiceId" },
                unique: true,
                filter: "[OriginalInvoiceId] IS NOT NULL AND [Status] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_XsltTemplates_CompanyId_Name",
                table: "XsltTemplates",
                columns: new[] { "CompanyId", "Name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_Invoices_CompanyId_OriginalInvoiceId",
                table: "Invoices",
                columns: new[] { "CompanyId", "OriginalInvoiceId" },
                principalTable: "Invoices",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_Invoices_CompanyId_OriginalInvoiceId",
                table: "Invoices");

            migrationBuilder.DropTable(
                name: "XsltTemplates");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_CompanyId_OriginalInvoiceId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "Kind",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "OriginalInvoiceId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "OriginalInvoiceIssueDate",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "OriginalInvoiceNumber",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "Profile",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "ReturnFinalized",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "VatTreatmentCode",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "WithheldVatAmount",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "WithholdingPercent",
                table: "Invoices");
        }
    }
}
