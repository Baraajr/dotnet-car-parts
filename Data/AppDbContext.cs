using CarParts.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CarParts.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options) { }

    public DbSet<Product> Products { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<Brand> Brands { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<Address> Addresses { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // --------------------
        // Product
        // --------------------

        modelBuilder.Entity<Product>(entity =>
        {
            entity.Property(p => p.Name).IsRequired().HasMaxLength(32);

            entity.HasIndex(p => p.Name).IsUnique();

            entity.Property(p => p.Description).IsRequired();

            entity.Property(p => p.Price).HasPrecision(10, 2);

            entity.Property(p => p.PriceAfterDiscount).HasPrecision(10, 2);

            entity
                .HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity
                .HasOne(p => p.Brand)
                .WithMany(b => b.Products)
                .HasForeignKey(p => p.BrandId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // --------------------
        // Category
        // --------------------

        modelBuilder.Entity<Category>(entity =>
        {
            entity.Property(c => c.Name).IsRequired().HasMaxLength(32);

            entity.HasIndex(c => c.Name).IsUnique();

            entity.Property(c => c.Slug).HasMaxLength(32);
        });

        // --------------------
        // Brand
        // --------------------

        modelBuilder.Entity<Brand>(entity =>
        {
            entity.Property(b => b.Name).IsRequired().HasMaxLength(32);

            entity.HasIndex(b => b.Name).IsUnique();

            entity.Property(b => b.Slug).HasMaxLength(32);
        });

        // --------------------
        // User
        // --------------------

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(u => u.Name).IsRequired().HasMaxLength(100);

            entity.Property(u => u.Email).IsRequired().HasMaxLength(255);

            entity.HasIndex(u => u.Email).IsUnique();

            entity.Property(u => u.Password).IsRequired();

            entity.Property(u => u.Slug).HasMaxLength(100);

            entity.Property(u => u.Phone).HasMaxLength(30);

            entity.Property(u => u.ProfileImg).HasMaxLength(500);

            entity.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);

            // User -> Addresses
            entity
                .HasMany(u => u.Addresses)
                .WithOne(a => a.User)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // User -> Wishlist -> Products
            entity
                .HasMany(u => u.Wishlist)
                .WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "UserWishlist",
                    j =>
                        j.HasOne<Product>()
                            .WithMany()
                            .HasForeignKey("ProductId")
                            .OnDelete(DeleteBehavior.Cascade),
                    j =>
                        j.HasOne<User>()
                            .WithMany()
                            .HasForeignKey("UserId")
                            .OnDelete(DeleteBehavior.Cascade)
                );
        });

        // --------------------
        // Address
        // --------------------

        modelBuilder.Entity<Address>(entity =>
        {
            entity.Property(a => a.Alias).IsRequired().HasMaxLength(50);

            entity.Property(a => a.Details).HasMaxLength(500);

            entity.Property(a => a.Phone).HasMaxLength(30);

            entity.Property(a => a.City).HasMaxLength(100);

            entity.Property(a => a.PostalCode).HasMaxLength(20);
        });
    }
}
