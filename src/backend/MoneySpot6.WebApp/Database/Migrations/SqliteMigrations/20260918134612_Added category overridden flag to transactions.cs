using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoneySpot6.WebApp.Database.Migrations.SqliteMigrations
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
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            // Existing category overrides were expressed as a non-null category id.
            migrationBuilder.Sql("""
                UPDATE "BankAccountTransactions"
                SET "Overridden_CategoryOverridden" = 1
                WHERE "Overridden_CategoryId" IS NOT NULL;
                """);
        }
    }
}
