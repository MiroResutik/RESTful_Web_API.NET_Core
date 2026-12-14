using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoyalCottages_API.Migrations;

/// <inheritdoc />
public partial class _20261210120257_AddCreatedDateToImages : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CottageImages",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CottageId = table.Column<int>(type: "int", nullable: false),
                ImageUrl = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                IsPrimary = table.Column<bool>(type: "bit", nullable: false),
                DisplayOrder = table.Column<int>(type: "int", nullable: false),
                CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CottageImages", x => x.Id);
                table.ForeignKey(
                    name: "FK_CottageImages_Cottage_CottageId",
                    column: x => x.CottageId,
                    principalTable: "Cottage",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CottageImages_CottageId",
            table: "CottageImages",
            column: "CottageId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CottageImages");
    }
}
