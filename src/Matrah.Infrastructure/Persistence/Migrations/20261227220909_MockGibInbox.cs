using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Matrah.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MockGibInbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "MockIncomingInvoiceId",
                table: "StockMovements",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MockIncomingInvoiceId",
                table: "AccountTransactions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MockIncomingInvoices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Ettn = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceNumber = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: false),
                    IssueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ReceivedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReplyByUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SupplierTitle = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    SupplierTaxNumber = table.Column<string>(type: "varchar(11)", unicode: false, maxLength: 11, nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    PayableAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    InvoiceXml = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    SupplierAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PostedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReversedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RespondedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResponseXml = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MockIncomingInvoices", x => x.Id);
                    table.UniqueConstraint("AK_MockIncomingInvoices_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_MockIncomingInvoices_Accounts_CompanyId_SupplierAccountId",
                        columns: x => new { x.CompanyId, x.SupplierAccountId },
                        principalTable: "Accounts",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MockIncomingInvoices_Products_CompanyId_ProductId",
                        columns: x => new { x.CompanyId, x.ProductId },
                        principalTable: "Products",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_CompanyId_MockIncomingInvoiceId",
                table: "StockMovements",
                columns: new[] { "CompanyId", "MockIncomingInvoiceId" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountTransactions_CompanyId_MockIncomingInvoiceId",
                table: "AccountTransactions",
                columns: new[] { "CompanyId", "MockIncomingInvoiceId" });

            migrationBuilder.CreateIndex(
                name: "IX_MockIncomingInvoices_CompanyId_ProductId",
                table: "MockIncomingInvoices",
                columns: new[] { "CompanyId", "ProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_MockIncomingInvoices_CompanyId_ReceivedAtUtc_Id",
                table: "MockIncomingInvoices",
                columns: new[] { "CompanyId", "ReceivedAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_MockIncomingInvoices_CompanyId_RequestId",
                table: "MockIncomingInvoices",
                columns: new[] { "CompanyId", "RequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MockIncomingInvoices_CompanyId_SupplierAccountId",
                table: "MockIncomingInvoices",
                columns: new[] { "CompanyId", "SupplierAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_MockIncomingInvoices_Ettn",
                table: "MockIncomingInvoices",
                column: "Ettn",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AccountTransactions_MockIncomingInvoices_CompanyId_MockIncomingInvoiceId",
                table: "AccountTransactions",
                columns: new[] { "CompanyId", "MockIncomingInvoiceId" },
                principalTable: "MockIncomingInvoices",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StockMovements_MockIncomingInvoices_CompanyId_MockIncomingInvoiceId",
                table: "StockMovements",
                columns: new[] { "CompanyId", "MockIncomingInvoiceId" },
                principalTable: "MockIncomingInvoices",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AccountTransactions_MockIncomingInvoices_CompanyId_MockIncomingInvoiceId",
                table: "AccountTransactions");

            migrationBuilder.DropForeignKey(
                name: "FK_StockMovements_MockIncomingInvoices_CompanyId_MockIncomingInvoiceId",
                table: "StockMovements");

            migrationBuilder.DropTable(
                name: "MockIncomingInvoices");

            migrationBuilder.DropIndex(
                name: "IX_StockMovements_CompanyId_MockIncomingInvoiceId",
                table: "StockMovements");

            migrationBuilder.DropIndex(
                name: "IX_AccountTransactions_CompanyId_MockIncomingInvoiceId",
                table: "AccountTransactions");

            migrationBuilder.DropColumn(
                name: "MockIncomingInvoiceId",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "MockIncomingInvoiceId",
                table: "AccountTransactions");
        }
    }
}
