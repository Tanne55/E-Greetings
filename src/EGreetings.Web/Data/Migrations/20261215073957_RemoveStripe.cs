using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EGreetings.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveStripe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Payments_StripeSessionId",
                table: "Payments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Payments_Provider",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "Provider",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "StripeSessionId",
                table: "Payments");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Provider",
                table: "Payments",
                type: "varchar(10)",
                nullable: false,
                defaultValue: "Transfer"); // mọi khoản còn lại đều là chuyển khoản

            migrationBuilder.AddColumn<string>(
                name: "StripeSessionId",
                table: "Payments",
                type: "varchar(100)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_StripeSessionId",
                table: "Payments",
                column: "StripeSessionId",
                unique: true,
                filter: "[StripeSessionId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Payments_Provider",
                table: "Payments",
                sql: "[Provider] IN ('Transfer','Stripe')");
        }
    }
}
