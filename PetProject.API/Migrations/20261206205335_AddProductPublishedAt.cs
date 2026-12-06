using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PetProject.API.Migrations
{
    /// <inheritdoc />
    public partial class AddProductPublishedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PublishedAt",
                table: "Products",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.Sql("""
                                 UPDATE "Products"
                                 SET "PublishedAt" = CURRENT_TIMESTAMP
                                 WHERE "IsPublished" = TRUE AND "PublishedAt" IS NULL;
                                 """);

            migrationBuilder.CreateIndex(
                name: "IX_Products_IsPublished_Name_Id",
                table: "Products",
                columns: new[] { "IsPublished", "Name", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Products_IsPublished_Price_Id",
                table: "Products",
                columns: new[] { "IsPublished", "Price", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Products_IsPublished_PublishedAt_Id",
                table: "Products",
                columns: new[] { "IsPublished", "PublishedAt", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_IsPublished_Name_Id",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_IsPublished_Price_Id",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Products_IsPublished_PublishedAt_Id",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "PublishedAt",
                table: "Products");
        }
    }
}
