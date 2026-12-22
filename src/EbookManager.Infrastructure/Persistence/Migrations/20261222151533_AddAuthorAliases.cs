using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EbookManager.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAuthorAliases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AuthorAliases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    OwnerId = table.Column<Guid>(type: "TEXT", nullable: false),
                    LinkedId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Name = table.Column<string>(type: "TEXT", nullable: true),
                    NormalizedName = table.Column<string>(type: "TEXT", nullable: true),
                    Kind = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthorAliases", x => x.Id);
                    table.CheckConstraint("CK_AuthorAliases_Source", "(LinkedId IS NOT NULL AND LinkedId <> OwnerId AND Name IS NULL AND NormalizedName IS NULL) OR (LinkedId IS NULL AND Name IS NOT NULL AND NormalizedName IS NOT NULL AND length(trim(Name)) > 0)");
                    table.ForeignKey(
                        name: "FK_AuthorAliases_Authors_LinkedId",
                        column: x => x.LinkedId,
                        principalTable: "Authors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AuthorAliases_Authors_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "Authors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuthorAliases_LinkedId",
                table: "AuthorAliases",
                column: "LinkedId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuthorAliases_NormalizedName",
                table: "AuthorAliases",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuthorAliases_OwnerId",
                table: "AuthorAliases",
                column: "OwnerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuthorAliases");
        }
    }
}
