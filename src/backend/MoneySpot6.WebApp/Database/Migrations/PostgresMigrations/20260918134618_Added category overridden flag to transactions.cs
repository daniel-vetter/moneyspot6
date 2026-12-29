using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoneySpot6.WebApp.Database.Migrations.PostgresMigrations
{
    /// <inheritdoc />
    public partial class Addedcategoryoverriddenflagtotransactions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Overridden_CategoryOverridden",
                table: "BankAccountTransactions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Existing category overrides were expressed as a non-null category id.
            migrationBuilder.Sql("""
                UPDATE "BankAccountTransactions"
                SET "Overridden_CategoryOverridden" = TRUE
                WHERE "Overridden_CategoryId" IS NOT NULL;
                """);
        }
    }
}
