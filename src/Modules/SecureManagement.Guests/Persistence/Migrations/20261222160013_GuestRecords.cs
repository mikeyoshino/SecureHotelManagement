using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureManagement.Guests.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GuestRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "guests");

            migrationBuilder.CreateTable(
                name: "guest",
                schema: "guests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Phone = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_guest", x => x.Id);
                    table.UniqueConstraint("AK_guest_tenant_id_Id", x => new { x.tenant_id, x.Id });
                });
            foreach (var table in new[] { "guests.guest" })
                migrationBuilder.Sql($"""
                    ALTER TABLE {table} ENABLE ROW LEVEL SECURITY;
                    ALTER TABLE {table} FORCE ROW LEVEL SECURITY;
                    CREATE POLICY hotel_scope ON {table} TO sm_hotel
                        USING (tenant_id = nullif(current_setting('app.tenant_id',true),'')::uuid)
                        WITH CHECK (tenant_id = nullif(current_setting('app.tenant_id',true),'')::uuid);
                    GRANT SELECT, INSERT, UPDATE ON {table} TO sm_hotel;
                    """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "guest",
                schema: "guests");
        }
    }
}
