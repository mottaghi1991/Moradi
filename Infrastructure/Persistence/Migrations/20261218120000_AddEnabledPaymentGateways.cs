using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations;

[DbContext(typeof(MyContext))]
[Migration("20261218120000_AddEnabledPaymentGateways")]
public partial class AddEnabledPaymentGateways : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "EnabledPaymentGateways",
            schema: "dbo",
            table: "Settings",
            type: "nvarchar(500)",
            maxLength: 500,
            nullable: false,
            defaultValue: "Zarinpal");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "EnabledPaymentGateways",
            schema: "dbo",
            table: "Settings");
    }
}
