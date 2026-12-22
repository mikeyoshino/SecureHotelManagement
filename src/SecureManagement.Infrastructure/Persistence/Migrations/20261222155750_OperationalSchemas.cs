using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureManagement.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OperationalSchemas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS btree_gist");
            foreach (var schema in new[] { "housekeeping", "maintenance", "guests", "reservations" })
                migrationBuilder.Sql($"CREATE SCHEMA {schema} AUTHORIZATION sm_migrate; GRANT USAGE ON SCHEMA {schema} TO sm_hotel;");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
