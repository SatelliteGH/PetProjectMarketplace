using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PetProject.API.Migrations
{
    /// <inheritdoc />
    public partial class FixProductDefaults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                                 ALTER TABLE "Products" ALTER COLUMN "CategoryId" DROP DEFAULT;
                                 ALTER TABLE "Products" ALTER COLUMN "SellerProfileId" DROP DEFAULT;
                                 """);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Products",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                                 ALTER TABLE "Products" ALTER COLUMN "CategoryId" SET DEFAULT 0;
                                 ALTER TABLE "Products" ALTER COLUMN "SellerProfileId" SET DEFAULT 0;
                                 """);

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Products");
        }
    }
}