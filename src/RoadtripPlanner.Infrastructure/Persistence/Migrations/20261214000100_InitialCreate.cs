using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace RoadtripPlanner.Infrastructure.Persistence.Migrations;

[DbContext(typeof(RoadtripDbContext))]
[Migration("20261214000100_InitialCreate")]
public sealed class InitialCreate : Migration
{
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
                table.ForeignKey("FK_roadtrip_countries_countries_cca3", x => x.cca3, "countries", "cca3", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_roadtrip_countries_roadtrips_user_id", x => x.user_id, "roadtrips", "user_id", onDelete: ReferentialAction.Cascade);
                table.CheckConstraint("ck_roadtrip_countries_position", "position > 0");
            });
        migrationBuilder.CreateIndex("IX_roadtrip_countries_cca3", "roadtrip_countries", "cca3");
        migrationBuilder.CreateIndex("IX_roadtrip_countries_user_id_position", "roadtrip_countries", new[] { "user_id", "position" }, unique: true);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("roadtrip_countries");
        migrationBuilder.DropTable("countries");
        migrationBuilder.DropTable("roadtrips");
    }
    protected override void BuildTargetModel(ModelBuilder modelBuilder) => InitialModel.Build(modelBuilder);
}
