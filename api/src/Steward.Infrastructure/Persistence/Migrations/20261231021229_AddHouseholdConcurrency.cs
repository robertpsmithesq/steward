using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Steward.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddHouseholdConcurrency : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>(
            name: "version",
            table: "households",
            type: "bigint",
            nullable: false,
            defaultValue: 0L);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "version",
            table: "households");
    }
}
