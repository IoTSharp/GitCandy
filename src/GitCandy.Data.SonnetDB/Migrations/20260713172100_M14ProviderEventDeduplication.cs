using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace GitCandy.Data.SonnetDB.Migrations
{
    /// <inheritdoc />
    public partial class M14ProviderEventDeduplication : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EnterpriseProviderEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INT", nullable: false)
                        .Annotation("SonnetDB:AutoIncrement", true),
                    ConnectionId = table.Column<long>(type: "INT", nullable: false),
                    EventId = table.Column<string>(type: "STRING", maxLength: 256, nullable: false),
                    PayloadHash = table.Column<string>(type: "STRING", maxLength: 64, nullable: false),
                    ReceivedAtUtc = table.Column<DateTime>(type: "DATETIME", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnterpriseProviderEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EnterpriseProviderEvents_EnterpriseConnections_ConnectionId",
                        column: x => x.ConnectionId,
                        principalTable: "EnterpriseConnections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EnterpriseProviderEvents_ConnectionId_EventId",
                table: "EnterpriseProviderEvents",
                columns: new[] { "ConnectionId", "EventId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnterpriseProviderEvents_ReceivedAtUtc",
                table: "EnterpriseProviderEvents",
                column: "ReceivedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EnterpriseProviderEvents");
        }
    }
}
