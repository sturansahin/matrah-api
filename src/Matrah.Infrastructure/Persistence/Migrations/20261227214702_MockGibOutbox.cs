using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Matrah.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MockGibOutbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MockGibEnvelopes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InvoiceNumber = table.Column<string>(type: "varchar(16)", unicode: false, maxLength: 16, nullable: false),
                    StatusCode = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MockGibEnvelopes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MockGibEnvelopes_Invoices_CompanyId_InvoiceId",
                        columns: x => new { x.CompanyId, x.InvoiceId },
                        principalTable: "Invoices",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MockGibEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EnvelopeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StatusCode = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MockGibEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MockGibEvents_MockGibEnvelopes_EnvelopeId",
                        column: x => x.EnvelopeId,
                        principalTable: "MockGibEnvelopes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MockGibEnvelopes_CompanyId_InvoiceId",
                table: "MockGibEnvelopes",
                columns: new[] { "CompanyId", "InvoiceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MockGibEvents_EnvelopeId_StatusCode",
                table: "MockGibEvents",
                columns: new[] { "EnvelopeId", "StatusCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MockGibEvents");

            migrationBuilder.DropTable(
                name: "MockGibEnvelopes");
        }
    }
}
