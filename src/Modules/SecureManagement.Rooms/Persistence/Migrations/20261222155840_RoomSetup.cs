using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureManagement.Rooms.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RoomSetup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Accessible",
                schema: "rooms",
                table: "room",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Active",
                schema: "rooms",
                table: "room",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "Adults",
                schema: "rooms",
                table: "room",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<Guid[]>(
                name: "Amenities",
                schema: "rooms",
                table: "room",
                type: "uuid[]",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Children",
                schema: "rooms",
                table: "room",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FloorId",
                schema: "rooms",
                table: "room",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                schema: "rooms",
                table: "room",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "Rate",
                schema: "rooms",
                table: "room",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Smoking",
                schema: "rooms",
                table: "room",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "TypeId",
                schema: "rooms",
                table: "room",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "Version",
                schema: "rooms",
                table: "room",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_room_tenant_id_id",
                schema: "rooms",
                table: "room",
                columns: new[] { "tenant_id", "id" });

            migrationBuilder.CreateTable(
                name: "amenity",
                schema: "rooms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_amenity", x => x.Id);
                    table.UniqueConstraint("AK_amenity_tenant_id_Id", x => new { x.tenant_id, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "building",
                schema: "rooms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_building", x => x.Id);
                    table.UniqueConstraint("AK_building_tenant_id_Id", x => new { x.tenant_id, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "receipt",
                schema: "rooms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    Actor = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    Digest = table.Column<string>(type: "text", nullable: false),
                    Result = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_receipt", x => x.Id);
                    table.UniqueConstraint("AK_receipt_tenant_id_Id", x => new { x.tenant_id, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "room_link",
                schema: "rooms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    First = table.Column<Guid>(type: "uuid", nullable: false),
                    Second = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_room_link", x => x.Id);
                    table.UniqueConstraint("AK_room_link_tenant_id_Id", x => new { x.tenant_id, x.Id });
                    table.CheckConstraint("ordered_link", "\"First\" < \"Second\"");
                    table.ForeignKey(
                        name: "FK_room_link_room_tenant_id_First",
                        columns: x => new { x.tenant_id, x.First },
                        principalSchema: "rooms",
                        principalTable: "room",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_room_link_room_tenant_id_Second",
                        columns: x => new { x.tenant_id, x.Second },
                        principalSchema: "rooms",
                        principalTable: "room",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "room_type",
                schema: "rooms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Beds = table.Column<string>(type: "text", nullable: false),
                    Adults = table.Column<int>(type: "integer", nullable: false),
                    Children = table.Column<int>(type: "integer", nullable: false),
                    Rate = table.Column<decimal>(type: "numeric", nullable: false),
                    Amenities = table.Column<Guid[]>(type: "uuid[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_room_type", x => x.Id);
                    table.UniqueConstraint("AK_room_type_tenant_id_Id", x => new { x.tenant_id, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "settings",
                schema: "rooms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false),
                    Zone = table.Column<string>(type: "text", nullable: false),
                    Checkout = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    Currency = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_settings", x => x.Id);
                    table.UniqueConstraint("AK_settings_tenant_id_Id", x => new { x.tenant_id, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "transition",
                schema: "rooms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    Actor = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    Resource = table.Column<Guid>(type: "uuid", nullable: false),
                    At = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Action = table.Column<string>(type: "text", nullable: false),
                    Before = table.Column<string>(type: "text", nullable: false),
                    After = table.Column<string>(type: "text", nullable: false),
                    Correlation = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_transition", x => x.Id);
                    table.UniqueConstraint("AK_transition_tenant_id_Id", x => new { x.tenant_id, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "floor",
                schema: "rooms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    BuildingId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_floor", x => x.Id);
                    table.UniqueConstraint("AK_floor_tenant_id_Id", x => new { x.tenant_id, x.Id });
                    table.ForeignKey(
                        name: "FK_floor_building_tenant_id_BuildingId",
                        columns: x => new { x.tenant_id, x.BuildingId },
                        principalSchema: "rooms",
                        principalTable: "building",
                        principalColumns: new[] { "tenant_id", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_room_tenant_id_FloorId",
                schema: "rooms",
                table: "room",
                columns: new[] { "tenant_id", "FloorId" });

            migrationBuilder.CreateIndex(
                name: "IX_room_tenant_id_TypeId",
                schema: "rooms",
                table: "room",
                columns: new[] { "tenant_id", "TypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_floor_tenant_id_BuildingId",
                schema: "rooms",
                table: "floor",
                columns: new[] { "tenant_id", "BuildingId" });

            migrationBuilder.CreateIndex(
                name: "IX_receipt_tenant_id_Actor_RequestId",
                schema: "rooms",
                table: "receipt",
                columns: new[] { "tenant_id", "Actor", "RequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_room_link_tenant_id_First_Second",
                schema: "rooms",
                table: "room_link",
                columns: new[] { "tenant_id", "First", "Second" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_room_link_tenant_id_Second",
                schema: "rooms",
                table: "room_link",
                columns: new[] { "tenant_id", "Second" });

            migrationBuilder.AddForeignKey(
                name: "FK_room_floor_tenant_id_FloorId",
                schema: "rooms",
                table: "room",
                columns: new[] { "tenant_id", "FloorId" },
                principalSchema: "rooms",
                principalTable: "floor",
                principalColumns: new[] { "tenant_id", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_room_room_type_tenant_id_TypeId",
                schema: "rooms",
                table: "room",
                columns: new[] { "tenant_id", "TypeId" },
                principalSchema: "rooms",
                principalTable: "room_type",
                principalColumns: new[] { "tenant_id", "Id" },
                onDelete: ReferentialAction.Restrict);
            foreach (var table in new[] { "rooms.building", "rooms.floor", "rooms.room_type", "rooms.amenity", "rooms.settings", "rooms.room_link", "rooms.receipt", "rooms.transition" })
                migrationBuilder.Sql($"""
                    ALTER TABLE {table} ENABLE ROW LEVEL SECURITY;
                    ALTER TABLE {table} FORCE ROW LEVEL SECURITY;
                    CREATE POLICY hotel_scope ON {table} TO sm_hotel
                        USING (tenant_id = nullif(current_setting('app.tenant_id',true),'')::uuid)
                        WITH CHECK (tenant_id = nullif(current_setting('app.tenant_id',true),'')::uuid);
                    GRANT SELECT, INSERT, UPDATE ON {table} TO sm_hotel;
                    """);
            migrationBuilder.Sql("""
                GRANT UPDATE ON rooms.room TO sm_hotel;
                REVOKE UPDATE ON rooms.receipt, rooms.transition FROM sm_hotel;
                GRANT DELETE ON rooms.building, rooms.floor, rooms.room_type, rooms.amenity, rooms.room_link TO sm_hotel;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_room_floor_tenant_id_FloorId",
                schema: "rooms",
                table: "room");

            migrationBuilder.DropForeignKey(
                name: "FK_room_room_type_tenant_id_TypeId",
                schema: "rooms",
                table: "room");

            migrationBuilder.DropTable(
                name: "amenity",
                schema: "rooms");

            migrationBuilder.DropTable(
                name: "floor",
                schema: "rooms");

            migrationBuilder.DropTable(
                name: "receipt",
                schema: "rooms");

            migrationBuilder.DropTable(
                name: "room_link",
                schema: "rooms");

            migrationBuilder.DropTable(
                name: "room_type",
                schema: "rooms");

            migrationBuilder.DropTable(
                name: "settings",
                schema: "rooms");

            migrationBuilder.DropTable(
                name: "transition",
                schema: "rooms");

            migrationBuilder.DropTable(
                name: "building",
                schema: "rooms");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_room_tenant_id_id",
                schema: "rooms",
                table: "room");

            migrationBuilder.DropIndex(
                name: "IX_room_tenant_id_FloorId",
                schema: "rooms",
                table: "room");

            migrationBuilder.DropIndex(
                name: "IX_room_tenant_id_TypeId",
                schema: "rooms",
                table: "room");

            migrationBuilder.DropColumn(
                name: "Accessible",
                schema: "rooms",
                table: "room");

            migrationBuilder.DropColumn(
                name: "Active",
                schema: "rooms",
                table: "room");

            migrationBuilder.DropColumn(
                name: "Adults",
                schema: "rooms",
                table: "room");

            migrationBuilder.DropColumn(
                name: "Amenities",
                schema: "rooms",
                table: "room");

            migrationBuilder.DropColumn(
                name: "Children",
                schema: "rooms",
                table: "room");

            migrationBuilder.DropColumn(
                name: "FloorId",
                schema: "rooms",
                table: "room");

            migrationBuilder.DropColumn(
                name: "Notes",
                schema: "rooms",
                table: "room");

            migrationBuilder.DropColumn(
                name: "Rate",
                schema: "rooms",
                table: "room");

            migrationBuilder.DropColumn(
                name: "Smoking",
                schema: "rooms",
                table: "room");

            migrationBuilder.DropColumn(
                name: "TypeId",
                schema: "rooms",
                table: "room");

            migrationBuilder.DropColumn(
                name: "Version",
                schema: "rooms",
                table: "room");
        }
    }
}
