using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureManagement.Maintenance.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RepairHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "maintenance");

            migrationBuilder.CreateTable(
                name: "repairticket",
                schema: "maintenance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoomId = table.Column<Guid>(type: "uuid", nullable: false),
                    Reporter = table.Column<Guid>(type: "uuid", nullable: false),
                    Reported = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Issue = table.Column<string>(type: "text", nullable: false),
                    Equipment = table.Column<string>(type: "text", nullable: false),
                    Team = table.Column<string>(type: "text", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: false),
                    Urgent = table.Column<bool>(type: "boolean", nullable: false),
                    Completed = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_repairticket", x => x.Id);
                    table.UniqueConstraint("AK_repairticket_tenant_id_Id", x => new { x.tenant_id, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "closure",
                schema: "maintenance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoomId = table.Column<Guid>(type: "uuid", nullable: false),
                    TicketId = table.Column<Guid>(type: "uuid", nullable: false),
                    Mode = table.Column<string>(type: "text", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    Estimate = table.Column<DateOnly>(type: "date", nullable: false),
                    Returned = table.Column<bool>(type: "boolean", nullable: false),
                    Deferred = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_closure", x => x.Id);
                    table.UniqueConstraint("AK_closure_tenant_id_Id", x => new { x.tenant_id, x.Id });
                    table.ForeignKey(
                        name: "FK_closure_repairticket_tenant_id_TicketId",
                        columns: x => new { x.tenant_id, x.TicketId },
                        principalSchema: "maintenance",
                        principalTable: "repairticket",
                        principalColumns: new[] { "tenant_id", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_closure_tenant_id_RoomId",
                schema: "maintenance",
                table: "closure",
                columns: new[] { "tenant_id", "RoomId" },
                unique: true,
                filter: "NOT \"Returned\"");

            migrationBuilder.CreateIndex(
                name: "IX_closure_tenant_id_TicketId",
                schema: "maintenance",
                table: "closure",
                columns: new[] { "tenant_id", "TicketId" });
            foreach (var table in new[] { "maintenance.repairticket", "maintenance.closure" })
                migrationBuilder.Sql($"""
                    ALTER TABLE {table} ENABLE ROW LEVEL SECURITY;
                    ALTER TABLE {table} FORCE ROW LEVEL SECURITY;
                    CREATE POLICY hotel_scope ON {table} TO sm_hotel
                        USING (tenant_id = nullif(current_setting('app.tenant_id',true),'')::uuid)
                        WITH CHECK (tenant_id = nullif(current_setting('app.tenant_id',true),'')::uuid);
                    GRANT SELECT, INSERT, UPDATE ON {table} TO sm_hotel;
                    """);
            migrationBuilder.Sql("""
                ALTER TABLE maintenance.repairticket ADD FOREIGN KEY (tenant_id, "RoomId") REFERENCES rooms.room(tenant_id,id);
                ALTER TABLE maintenance.closure ADD FOREIGN KEY (tenant_id, "RoomId") REFERENCES rooms.room(tenant_id,id);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "closure",
                schema: "maintenance");

            migrationBuilder.DropTable(
                name: "repairticket",
                schema: "maintenance");
        }
    }
}
