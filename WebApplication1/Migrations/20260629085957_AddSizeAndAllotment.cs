using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebApplication1.Migrations
{
    /// <inheritdoc />
    public partial class AddSizeAndAllotment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SubProjectId",
                table: "Properties",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Size",
                table: "Customers",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "Allotments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    PropertyId = table.Column<int>(type: "int", nullable: false),
                    AllotmentDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Allotments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Allotments_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Allotments_Properties_PropertyId",
                        column: x => x.PropertyId,
                        principalTable: "Properties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Properties_SubProjectId",
                table: "Properties",
                column: "SubProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_Allotments_CustomerId",
                table: "Allotments",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_Allotments_PropertyId",
                table: "Allotments",
                column: "PropertyId");

            migrationBuilder.AddForeignKey(
                name: "FK_Properties_SubProjects_SubProjectId",
                table: "Properties",
                column: "SubProjectId",
                principalTable: "SubProjects",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Properties_SubProjects_SubProjectId",
                table: "Properties");

            migrationBuilder.DropTable(
                name: "Allotments");

            migrationBuilder.DropIndex(
                name: "IX_Properties_SubProjectId",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "SubProjectId",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "Size",
                table: "Customers");
        }
    }
}
