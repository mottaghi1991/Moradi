using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System;

#nullable disable

namespace Infrastructure.Persistence.Migrations;

[DbContext(typeof(MyContext))]
[Migration("20261202120000_AddPaymentGatewayInfrastructure")]
public partial class AddPaymentGatewayInfrastructure : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ActivePaymentGateway", schema: "dbo", table: "Settings",
            type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "Zarinpal");

        migrationBuilder.CreateTable(
            name: "PaymentTransactions", schema: "dbo",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OrderType = table.Column<int>(type: "int", nullable: false),
                OrderId = table.Column<int>(type: "int", nullable: false),
                Gateway = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                GatewayToken = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                ReferenceId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                Status = table.Column<int>(type: "int", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                VerifiedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_PaymentTransactions", transaction => transaction.Id));

        migrationBuilder.CreateIndex("IX_PaymentTransactions_OrderType_OrderId", "PaymentTransactions",
            new[] { "OrderType", "OrderId" }, schema: "dbo");
        migrationBuilder.CreateIndex("IX_PaymentTransactions_Gateway_GatewayToken", "PaymentTransactions",
            new[] { "Gateway", "GatewayToken" }, schema: "dbo", unique: true, filter: "[GatewayToken] IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("PaymentTransactions", "dbo");
        migrationBuilder.DropColumn("ActivePaymentGateway", "Settings", "dbo");
    }
}
