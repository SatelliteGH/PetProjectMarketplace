using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PetProject.API.Migrations
{
    /// <inheritdoc />
    public partial class AddCartNameAndDefault : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsDefault",
                table: "Carts",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "Carts",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "UX_Carts_BuyerId_Default",
                table: "Carts",
                columns: new[] { "IsDefault", "BuyerId" },
                unique: true,
                filter: "\"IsDefault\" = TRUE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Carts_BuyerId_Default",
                table: "Carts");

            migrationBuilder.DropColumn(
                name: "IsDefault",
                table: "Carts");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "Carts");
        }
    }
}
