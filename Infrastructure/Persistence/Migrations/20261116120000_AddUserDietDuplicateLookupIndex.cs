using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    [DbContext(typeof(MyContext))]
    [Migration("20261116120000_AddUserDietDuplicateLookupIndex")]
    public partial class AddUserDietDuplicateLookupIndex : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_UserDiet_UserId_DietId_ParentId",
                schema: "dbo",
                table: "UserDiet",
                columns: new[] { "UserId", "DietId", "ParentId" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserDiet_UserId_DietId_ParentId",
                schema: "dbo",
                table: "UserDiet");
        }
    }
}
