using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Domain.Entities;
using System.Text.Json;

namespace Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<ProductRequest> ProductRequests { get; set; }
    public DbSet<Domain.Entities.Seller> Sellers { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ProductRequest>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.VtexProductId).IsRequired().HasMaxLength(100);
            entity.Property(e => e.ProductName).IsRequired().HasMaxLength(500);
            entity.Property(e => e.ProductImage).HasMaxLength(1000);
            entity.Property(e => e.ProductPrice).HasPrecision(18, 2);
            entity.Property(e => e.UserEmail).IsRequired().HasMaxLength(255);
            entity.Property(e => e.UserName).IsRequired().HasMaxLength(255);
            entity.Property(e => e.SessionId).IsRequired().HasMaxLength(500); // ChatGPT widgetSessionId
            entity.Property(e => e.SuggestedPrice).HasPrecision(18, 2);
            entity.Property(e => e.AdminAcceptedPrice).HasPrecision(18, 2);
            entity.Property(e => e.Status).HasConversion<int>();
        });

        modelBuilder.Entity<Domain.Entities.Seller>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ShopKey).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(255);
            entity.Property(e => e.Provider).HasConversion<int>();
            entity.HasIndex(e => e.ShopKey).IsUnique();
        });
    }
}
