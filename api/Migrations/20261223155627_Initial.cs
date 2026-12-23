using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Weather.Api.Migrations;

/// <inheritdoc />
public partial class _20261223155627_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Cache",
            columns: table => new
            {
                Key = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                Payload = table.Column<string>(type: "text", nullable: false),
                FetchedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Cache", x => x.Key);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Cache_FetchedAt",
            table: "Cache",
            column: "FetchedAt");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Cache");
    }
}
