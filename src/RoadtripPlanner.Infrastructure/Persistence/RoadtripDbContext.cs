using RoadtripPlanner.Infrastructure.Persistence.Entities;

namespace RoadtripPlanner.Infrastructure.Persistence;
public sealed class RoadtripDbContext(DbContextOptions<RoadtripDbContext> options) : DbContext(options)
{
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<Roadtrip> Roadtrips => Set<Roadtrip>();
    public DbSet<RoadtripCountry> RoadtripCountries => Set<RoadtripCountry>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Country>(b =>
        {
            b.ToTable("countries", t =>
            {
                t.HasCheckConstraint("ck_countries_cca3", "cca3 ~ '^[A-Z]{3}$'");
                t.HasCheckConstraint("ck_countries_population", "population >= 0");
            });
            b.HasKey(x => x.CountryCode);
            b.Property(x => x.CountryCode).HasColumnName("cca3").HasMaxLength(3);
            b.Property(x => x.CommonName).HasColumnName("common_name").IsRequired();
            b.PrimitiveCollection(x => x.Capitals).HasColumnName("capitals").HasColumnType("text[]").IsRequired().ElementType().IsRequired();
            b.Property(x => x.Region).HasColumnName("region").IsRequired();
            b.Property(x => x.Population).HasColumnName("population");
            b.Property(x => x.FlagUrl).HasColumnName("flag_url").IsRequired();
        });
        model.Entity<Roadtrip>(b =>
        {
            b.ToTable("roadtrips", t => t.HasCheckConstraint("ck_roadtrips_version", "version > 0"));
            b.HasKey(x => x.UserId);
            b.Property(x => x.UserId).HasColumnName("user_id");
            b.Property(x => x.Version).HasColumnName("version");
            b.HasMany(x => x.Countries).WithOne().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        model.Entity<RoadtripCountry>(b =>
        {
            b.ToTable("roadtrip_countries", t => t.HasCheckConstraint("ck_roadtrip_countries_position", "position > 0"));
            b.HasKey(x => new { x.UserId, x.CountryCode });
            b.Property(x => x.UserId).HasColumnName("user_id");
            b.Property(x => x.CountryCode).HasColumnName("cca3").HasMaxLength(3);
            b.Property(x => x.Position).HasColumnName("position");
            b.HasIndex(x => new { x.UserId, x.Position }).IsUnique();
            b.HasOne<Country>().WithMany().HasForeignKey(x => x.CountryCode).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
