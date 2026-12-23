using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Weather.Api.Migrations;

/// <inheritdoc />
public partial class _20261223161009_Subscribers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Subscribers",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Subscribers", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Subscribers_Email",
            table: "Subscribers",
            column: "Email",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Subscribers");
    }
}
