using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Voluntro.Api.IntegrationTests.Sample.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueCustomerName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_customers_name",
                schema: "sample",
                table: "customers",
                column: "name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_customers_name",
                schema: "sample",
                table: "customers");
        }
    }
}
