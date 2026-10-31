using eShopModernized.Models;
using Microsoft.EntityFrameworkCore;

namespace eShopModernized.Data;

public class CatalogContext(DbContextOptions<CatalogContext> options) : DbContext(options)
{
    public DbSet<CatalogItem> CatalogItems => Set<CatalogItem>();
    public DbSet<CatalogBrand> CatalogBrands => Set<CatalogBrand>();
    public DbSet<CatalogType> CatalogTypes => Set<CatalogType>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<CatalogType>(entity =>
        {
            entity.ToTable("CatalogType");
            entity.HasKey(ci => ci.Id);
            entity.Property(ci => ci.Id).IsRequired();
            entity.Property(cb => cb.Type).IsRequired().HasMaxLength(100);
        });

        builder.Entity<CatalogBrand>(entity =>
        {
            entity.ToTable("CatalogBrand");
            entity.HasKey(ci => ci.Id);
            entity.Property(ci => ci.Id).IsRequired();
            entity.Property(cb => cb.Brand).IsRequired().HasMaxLength(100);
        });

        builder.Entity<CatalogItem>(entity =>
        {
            entity.ToTable("Catalog");
            entity.HasKey(ci => ci.Id);
            entity.Property(ci => ci.Id).ValueGeneratedNever().IsRequired();
            entity.Property(ci => ci.Name).IsRequired().HasMaxLength(50);
            entity.Property(ci => ci.Price).IsRequired();
            entity.Property(ci => ci.PictureFileName).IsRequired();
            entity.Ignore(ci => ci.PictureUri);
            entity.HasOne(ci => ci.CatalogBrand)
                .WithMany()
                .HasForeignKey(ci => ci.CatalogBrandId)
                .IsRequired();
            entity.HasOne(ci => ci.CatalogType)
                .WithMany()
                .HasForeignKey(ci => ci.CatalogTypeId)
                .IsRequired();
        });

        base.OnModelCreating(builder);
    }
}
