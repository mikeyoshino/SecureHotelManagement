using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureManagement.Rooms.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialRooms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "rooms");

            migrationBuilder.CreateTable(
                name: "audit",
                schema: "rooms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    Actor = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "text", nullable: false),
                    Resource = table.Column<Guid>(type: "uuid", nullable: false),
                    Correlation = table.Column<string>(type: "text", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "room",
                schema: "rooms",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_room", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "uq_room_number",
                schema: "rooms",
                table: "room",
                columns: new[] { "tenant_id", "number" },
                unique: true);

            foreach (var table in new[] { "room", "audit" })
            {
                migrationBuilder.Sql($"""
                    ALTER TABLE rooms.{table} ENABLE ROW LEVEL SECURITY;
                    ALTER TABLE rooms.{table} FORCE ROW LEVEL SECURITY;
                    CREATE POLICY hotel_scope ON rooms.{table} TO sm_hotel
                      USING (tenant_id = nullif(current_setting('app.tenant_id', true), '')::uuid)
                      WITH CHECK (tenant_id = nullif(current_setting('app.tenant_id', true), '')::uuid);
                    """);
            }
            migrationBuilder.Sql("""
                GRANT SELECT, INSERT ON rooms.room TO sm_hotel;
                GRANT INSERT ON rooms.audit TO sm_hotel;
                DO $$
                BEGIN
                    IF current_database() = 'hotel_test' THEN
                        GRANT SELECT ON rooms.audit TO sm_observer;
                        CREATE POLICY test_audit ON rooms.audit FOR SELECT TO sm_observer USING (true);
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit",
                schema: "rooms");

            migrationBuilder.DropTable(
                name: "room",
                schema: "rooms");
        }
    }
}
