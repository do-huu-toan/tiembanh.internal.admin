using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlowerShop.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderTotalPaidAmount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "TotalPaidAmount",
                table: "Orders",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.Sql(
                """
                UPDATE Orders
                SET TotalPaidAmount = CASE
                    WHEN CompletionPaymentAmount IS NULL THEN DepositAmount
                    WHEN Status = 'COMPLETED'
                         AND RemainingAmount = 0
                         AND DepositAmount >= TotalAmount
                        THEN DepositAmount + CompletionPaymentChangeAmount
                    ELSE DepositAmount + CompletionPaymentAmount
                END
                WHERE TotalPaidAmount IS NULL OR TotalPaidAmount = 0;
                """);

            migrationBuilder.DropColumn(
                name: "CompletionPaymentChangeAmount",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "RemainingAmount",
                table: "Orders");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CompletionPaymentChangeAmount",
                table: "Orders",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "RemainingAmount",
                table: "Orders",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.DropColumn(
                name: "TotalPaidAmount",
                table: "Orders");
        }
    }
}
