using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace RoadtripPlanner.Infrastructure.Persistence.Migrations;

[DbContext(typeof(RoadtripDbContext))]
public sealed class RoadtripDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder) => InitialModel.Build(modelBuilder);
}

// Baseline model for the initial migration and current snapshot. The CountryCode
// CLR property name is mapped to the original cca3 column; the relational schema is unchanged.
// For future schema changes, generate a new migration and let EF update the snapshot.
internal static class InitialModel
{
    public static void Build(ModelBuilder model)
    {
        model.HasAnnotation("ProductVersion", "10.0.0").HasAnnotation("Relational:MaxIdentifierLength", 63);
        NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(model);
        model.Entity("RoadtripPlanner.Infrastructure.Persistence.Entities.Country", b =>
        {
            b.Property<string>("CountryCode").HasMaxLength(3).HasColumnType("character varying(3)").HasColumnName("cca3");
            b.Property<string>("CommonName").IsRequired().HasColumnType("text").HasColumnName("common_name");
            b.PrimitiveCollection<string[]>("Capitals").IsRequired().HasColumnType("text[]").HasColumnName("capitals").ElementType().IsRequired();
            b.Property<string>("Region").IsRequired().HasColumnType("text").HasColumnName("region");
            b.Property<long>("Population").HasColumnType("bigint").HasColumnName("population");
            b.Property<string>("FlagUrl").IsRequired().HasColumnType("text").HasColumnName("flag_url");
            b.HasKey("CountryCode");
            b.ToTable("countries", t =>
            {
                t.HasCheckConstraint("ck_countries_cca3", "cca3 ~ '^[A-Z]{3}$'");
                t.HasCheckConstraint("ck_countries_population", "population >= 0");
            });
        });
        model.Entity("RoadtripPlanner.Infrastructure.Persistence.Entities.Roadtrip", b =>
        {
            b.Property<string>("UserId").HasColumnType("text").HasColumnName("user_id");
            b.Property<long>("Version").HasColumnType("bigint").HasColumnName("version");
            b.HasKey("UserId");
            b.ToTable("roadtrips", t => t.HasCheckConstraint("ck_roadtrips_version", "version > 0"));
        });
        model.Entity("RoadtripPlanner.Infrastructure.Persistence.Entities.RoadtripCountry", b =>
        {
            b.Property<string>("UserId").HasColumnType("text").HasColumnName("user_id");
            b.Property<string>("CountryCode").HasMaxLength(3).HasColumnType("character varying(3)").HasColumnName("cca3");
            b.Property<int>("Position").HasColumnType("integer").HasColumnName("position");
            b.HasKey("UserId", "CountryCode");
            b.HasIndex("CountryCode");
            b.HasIndex("UserId", "Position").IsUnique();
            b.ToTable("roadtrip_countries", t => t.HasCheckConstraint("ck_roadtrip_countries_position", "position > 0"));
        });
        model.Entity("RoadtripPlanner.Infrastructure.Persistence.Entities.RoadtripCountry", b =>
        {
            b.HasOne("RoadtripPlanner.Infrastructure.Persistence.Entities.Country", null).WithMany()
                .HasForeignKey("CountryCode").OnDelete(DeleteBehavior.Restrict).IsRequired();
            b.HasOne("RoadtripPlanner.Infrastructure.Persistence.Entities.Roadtrip", null).WithMany("Countries")
                .HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade).IsRequired();
        });
        model.Entity("RoadtripPlanner.Infrastructure.Persistence.Entities.Roadtrip", b => b.Navigation("Countries"));
    }
}
