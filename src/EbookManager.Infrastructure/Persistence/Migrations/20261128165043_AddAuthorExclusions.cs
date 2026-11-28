using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EbookManager.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAuthorExclusions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AuthorExclusions",
                columns: table => new
                {
                    FirstAuthorId = table.Column<Guid>(type: "TEXT", nullable: false),
                    SecondAuthorId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthorExclusions", x => new { x.FirstAuthorId, x.SecondAuthorId });
                    table.ForeignKey(
                        name: "FK_AuthorExclusions_Authors_FirstAuthorId",
                        column: x => x.FirstAuthorId,
                        principalTable: "Authors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AuthorExclusions_Authors_SecondAuthorId",
                        column: x => x.SecondAuthorId,
                        principalTable: "Authors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuthorExclusions_SecondAuthorId",
                table: "AuthorExclusions",
                column: "SecondAuthorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuthorExclusions");
        }
    }
}
