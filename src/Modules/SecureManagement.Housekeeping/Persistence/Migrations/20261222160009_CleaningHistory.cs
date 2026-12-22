using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureManagement.Housekeeping.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CleaningHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "housekeeping");

            migrationBuilder.CreateTable(
                name: "cleaningjob",
                schema: "housekeeping",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoomId = table.Column<Guid>(type: "uuid", nullable: false),
                    State = table.Column<string>(type: "text", nullable: false),
                    Closed = table.Column<bool>(type: "boolean", nullable: false),
                    Suspended = table.Column<bool>(type: "boolean", nullable: false),
                    Assignee = table.Column<Guid>(type: "uuid", nullable: true),
                    Submitter = table.Column<Guid>(type: "uuid", nullable: true),
                    Workers = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    Inspector = table.Column<Guid>(type: "uuid", nullable: true),
                    Predecessor = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewRequired = table.Column<bool>(type: "boolean", nullable: false),
                    Decisions = table.Column<string[]>(type: "text[]", nullable: false),
                    Urgent = table.Column<bool>(type: "boolean", nullable: false),
                    PostMaintenance = table.Column<bool>(type: "boolean", nullable: false),
                    Task = table.Column<string>(type: "text", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    History = table.Column<string[]>(type: "text[]", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cleaningjob", x => x.Id);
                    table.UniqueConstraint("AK_cleaningjob_tenant_id_Id", x => new { x.tenant_id, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "inspectionpolicy",
                schema: "housekeeping",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    Mode = table.Column<string>(type: "text", nullable: false),
                    Types = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    Vip = table.Column<bool>(type: "boolean", nullable: false),
                    Repair = table.Column<bool>(type: "boolean", nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inspectionpolicy", x => x.Id);
                    table.UniqueConstraint("AK_inspectionpolicy_tenant_id_Id", x => new { x.tenant_id, x.Id });
                });

            migrationBuilder.CreateIndex(
                name: "IX_cleaningjob_tenant_id_RoomId",
                schema: "housekeeping",
                table: "cleaningjob",
                columns: new[] { "tenant_id", "RoomId" },
                unique: true,
                filter: "NOT \"Closed\"");

            migrationBuilder.CreateIndex(
                name: "IX_inspectionpolicy_tenant_id",
                schema: "housekeeping",
                table: "inspectionpolicy",
                column: "tenant_id",
                unique: true);
            foreach (var table in new[] { "housekeeping.inspectionpolicy", "housekeeping.cleaningjob" })
                migrationBuilder.Sql($"""
                    ALTER TABLE {table} ENABLE ROW LEVEL SECURITY;
                    ALTER TABLE {table} FORCE ROW LEVEL SECURITY;
                    CREATE POLICY hotel_scope ON {table} TO sm_hotel
                        USING (tenant_id = nullif(current_setting('app.tenant_id',true),'')::uuid)
                        WITH CHECK (tenant_id = nullif(current_setting('app.tenant_id',true),'')::uuid);
                    GRANT SELECT, INSERT, UPDATE ON {table} TO sm_hotel;
                    """);
            migrationBuilder.Sql("""
                ALTER TABLE housekeeping.cleaningjob ADD FOREIGN KEY (tenant_id, "RoomId") REFERENCES rooms.room(tenant_id,id);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cleaningjob",
                schema: "housekeeping");

            migrationBuilder.DropTable(
                name: "inspectionpolicy",
                schema: "housekeeping");
        }
    }
}
