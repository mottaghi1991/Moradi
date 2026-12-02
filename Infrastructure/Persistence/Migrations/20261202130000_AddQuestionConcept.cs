using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations;

[DbContext(typeof(MyContext))]
[Migration("20261202130000_AddQuestionConcept")]
public partial class AddQuestionConcept : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'dbo.Questions', N'Concept') IS NULL
                ALTER TABLE dbo.Questions ADD Concept INT NULL;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("Concept", "Questions", "dbo");
    }
}
