using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureManagement.Reservations.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReservationInventory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "reservations");

            migrationBuilder.CreateTable(
                name: "allocation",
                schema: "reservations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoomId = table.Column<Guid>(type: "uuid", nullable: false),
                    GroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    GuestId = table.Column<Guid>(type: "uuid", nullable: false),
                    Arrival = table.Column<DateOnly>(type: "date", nullable: false),
                    Departure = table.Column<DateOnly>(type: "date", nullable: false),
                    Expires = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Source = table.Column<string>(type: "text", nullable: false),
                    Requests = table.Column<string>(type: "text", nullable: false),
                    Adults = table.Column<int>(type: "integer", nullable: false),
                    Children = table.Column<int>(type: "integer", nullable: false),
                    Rate = table.Column<decimal>(type: "numeric", nullable: false),
                    Vip = table.Column<bool>(type: "boolean", nullable: false),
                    Waiting = table.Column<bool>(type: "boolean", nullable: false),
                    Acknowledged = table.Column<bool>(type: "boolean", nullable: false),
                    Cancellation = table.Column<string>(type: "text", nullable: true),
                    Decisions = table.Column<string[]>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_allocation", x => x.Id);
                    table.UniqueConstraint("AK_allocation_tenant_id_Id", x => new { x.tenant_id, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "stay",
                schema: "reservations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoomId = table.Column<Guid>(type: "uuid", nullable: false),
                    AllocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Arrived = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Ended = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Departure = table.Column<DateOnly>(type: "date", nullable: false),
                    Late = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    Dnd = table.Column<bool>(type: "boolean", nullable: false),
                    Verified = table.Column<bool>(type: "boolean", nullable: false),
                    Terms = table.Column<bool>(type: "boolean", nullable: false),
                    Acknowledged = table.Column<bool>(type: "boolean", nullable: false),
                    MoveReason = table.Column<string>(type: "text", nullable: false),
                    Settlement = table.Column<string>(type: "text", nullable: true),
                    ChecksComplete = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stay", x => x.Id);
                    table.UniqueConstraint("AK_stay_tenant_id_Id", x => new { x.tenant_id, x.Id });
                    table.ForeignKey(
                        name: "FK_stay_allocation_tenant_id_AllocationId",
                        columns: x => new { x.tenant_id, x.AllocationId },
                        principalSchema: "reservations",
                        principalTable: "allocation",
                        principalColumns: new[] { "tenant_id", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_allocation_tenant_id_RoomId_Status",
                schema: "reservations",
                table: "allocation",
                columns: new[] { "tenant_id", "RoomId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_stay_tenant_id_AllocationId",
                schema: "reservations",
                table: "stay",
                columns: new[] { "tenant_id", "AllocationId" });

            migrationBuilder.CreateIndex(
                name: "IX_stay_tenant_id_RoomId",
                schema: "reservations",
                table: "stay",
                columns: new[] { "tenant_id", "RoomId" },
                unique: true,
                filter: "\"Ended\" IS NULL");
            foreach (var table in new[] { "reservations.allocation", "reservations.stay" })
                migrationBuilder.Sql($"""
                    ALTER TABLE {table} ENABLE ROW LEVEL SECURITY;
                    ALTER TABLE {table} FORCE ROW LEVEL SECURITY;
                    CREATE POLICY hotel_scope ON {table} TO sm_hotel
                        USING (tenant_id = nullif(current_setting('app.tenant_id',true),'')::uuid)
                        WITH CHECK (tenant_id = nullif(current_setting('app.tenant_id',true),'')::uuid);
                    GRANT SELECT, INSERT, UPDATE ON {table} TO sm_hotel;
                    """);
            migrationBuilder.Sql("""
                ALTER TABLE reservations.stay ADD FOREIGN KEY (tenant_id, "RoomId") REFERENCES rooms.room(tenant_id,id);
                ALTER TABLE reservations.allocation ADD FOREIGN KEY (tenant_id, "RoomId") REFERENCES rooms.room(tenant_id,id);
                ALTER TABLE reservations.allocation ADD FOREIGN KEY (tenant_id, "GuestId") REFERENCES guests.guest(tenant_id,"Id");
                ALTER TABLE reservations.allocation ADD CONSTRAINT valid_dates CHECK ("Departure" > "Arrival");
                ALTER TABLE reservations.allocation ADD CONSTRAINT no_overlap
                    EXCLUDE USING gist (tenant_id WITH =, "RoomId" WITH =, daterange("Arrival","Departure",'[)') WITH &&)
                    WHERE ("Status" IN ('Held','Confirmed','InHouse')) DEFERRABLE INITIALLY DEFERRED;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "stay",
                schema: "reservations");

            migrationBuilder.DropTable(
                name: "allocation",
                schema: "reservations");
        }
    }
}
