using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EGreetings.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class SepayPayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PayCode",
                table: "Payments",
                type: "varchar(20)",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SepayId",
                table: "Payments",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_PayCode",
                table: "Payments",
                column: "PayCode",
                unique: true,
                filter: "[PayCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Payments_SepayId",
                table: "Payments",
                column: "SepayId",
                unique: true,
                filter: "[SepayId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Payments_PayCode",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Payments_SepayId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "PayCode",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "SepayId",
                table: "Payments");
        }
    }
}
