using GAM106.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GAM106.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Player> Players => Set<Player>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<Inventory> Inventories => Set<Inventory>();
    public DbSet<Purchase> Purchases => Set<Purchase>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Player>(e =>
        {
            e.ToTable("Player");
            e.HasKey(x => x.PlayerId);
            e.Property(x => x.PlayerId).ValueGeneratedOnAdd();
            e.Property(x => x.Username).HasMaxLength(20).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(50).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(255).IsRequired();
            e.Property(x => x.Role).HasMaxLength(10).IsRequired().HasDefaultValue("Player");
            e.Property(x => x.TokenVersion).HasDefaultValue(0);
            e.HasIndex(x => x.Username).IsUnique().HasDatabaseName("IX_Player_Username");
        });

        modelBuilder.Entity<Item>(e =>
        {
            e.ToTable("Item");
            e.HasKey(x => x.ItemId);
            e.Property(x => x.ItemId).ValueGeneratedOnAdd();
            e.Property(x => x.ItemName).HasMaxLength(50).IsRequired();
            e.Property(x => x.Type).HasMaxLength(10).IsRequired();
            e.HasIndex(x => x.ItemName).IsUnique().HasDatabaseName("IX_Item_ItemName");
        });

        modelBuilder.Entity<Inventory>(e =>
        {
            e.ToTable("Inventory");
            e.HasKey(x => new { x.PlayerId, x.ItemId });
            e.HasOne(x => x.Player).WithMany(p => p.Inventories)
                .HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Item).WithMany(i => i.Inventories)
                .HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Purchase>(e =>
        {
            e.ToTable("Purchase");
            e.HasKey(x => x.PurchaseId);
            e.Property(x => x.PurchaseId).ValueGeneratedOnAdd();
            e.HasOne(x => x.Player).WithMany(p => p.Purchases)
                .HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Item).WithMany(i => i.Purchases)
                .HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.CreatedAt).HasColumnType("datetime");
        });
    }
}
