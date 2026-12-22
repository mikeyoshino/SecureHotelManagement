using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureManagement.Identity.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StaffRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Role",
                schema: "auth",
                table: "Memberships",
                type: "integer",
                nullable: false,
                defaultValue: 0);
            migrationBuilder.Sql("""UPDATE auth."Memberships" SET "Role" = 1 WHERE "Manager" IS TRUE;""");
            migrationBuilder.DropColumn(name: "Manager", schema: "auth", table: "Memberships");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Manager",
                schema: "auth",
                table: "Memberships",
                type: "boolean",
                nullable: false,
                defaultValue: false);
            migrationBuilder.Sql("""UPDATE auth."Memberships" SET "Manager" = TRUE WHERE "Role" = 1;""");
            migrationBuilder.DropColumn(name: "Role", schema: "auth", table: "Memberships");
        }
    }
}

