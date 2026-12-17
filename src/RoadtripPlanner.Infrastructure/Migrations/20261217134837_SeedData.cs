using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RoadtripPlanner.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "countries",
                columns: table => new
                {
                    cca3 = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    common_name = table.Column<string>(type: "text", nullable: false),
                    capitals = table.Column<string[]>(type: "text[]", nullable: false),
                    region = table.Column<string>(type: "text", nullable: false),
                    population = table.Column<long>(type: "bigint", nullable: false),
                    flag_url = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_countries", x => x.cca3);
                    table.CheckConstraint("ck_countries_cca3", "cca3 ~ '^[A-Z]{3}$'");
                    table.CheckConstraint("ck_countries_population", "population >= 0");
                });

            migrationBuilder.CreateTable(
                name: "roadtrips",
                columns: table => new
                {
                    user_id = table.Column<string>(type: "text", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roadtrips", x => x.user_id);
                    table.CheckConstraint("ck_roadtrips_version", "version > 0");
                });

            migrationBuilder.CreateTable(
                name: "roadtrip_countries",
                columns: table => new
                {
                    user_id = table.Column<string>(type: "text", nullable: false),
                    cca3 = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roadtrip_countries", x => new { x.user_id, x.cca3 });
                    table.CheckConstraint("ck_roadtrip_countries_position", "position > 0");
                    table.ForeignKey(
                        name: "FK_roadtrip_countries_countries_cca3",
                        column: x => x.cca3,
                        principalTable: "countries",
                        principalColumn: "cca3",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_roadtrip_countries_roadtrips_user_id",
                        column: x => x.user_id,
                        principalTable: "roadtrips",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_roadtrip_countries_cca3",
                table: "roadtrip_countries",
                column: "cca3");

            migrationBuilder.CreateIndex(
                name: "IX_roadtrip_countries_user_id_position",
                table: "roadtrip_countries",
                columns: new[] { "user_id", "position" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "roadtrip_countries");

            migrationBuilder.DropTable(
                name: "countries");

            migrationBuilder.DropTable(
                name: "roadtrips");
        }
    }
}
