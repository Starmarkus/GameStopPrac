using GameStop.Models;
using Microsoft.EntityFrameworkCore;

namespace GameStop.Data
{
    public class GameStopDbContext : DbContext
    {
        public GameStopDbContext(DbContextOptions<GameStopDbContext> options)
            : base(options)
        {
        }

        public DbSet<Role> Roles => Set<Role>();
        public DbSet<AppUser> AppUsers => Set<AppUser>();
        public DbSet<Game> Games => Set<Game>();
        public DbSet<Inventory> Inventory => Set<Inventory>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Role>().ToTable("Roles");
            modelBuilder.Entity<AppUser>().ToTable("AppUsers");
            modelBuilder.Entity<Game>().ToTable("Games");
            modelBuilder.Entity<Inventory>().ToTable("Inventory");
            modelBuilder.Entity<Order>().ToTable("Orders");
            modelBuilder.Entity<OrderItem>().ToTable("OrderItems");

            // Explicit primary keys
            modelBuilder.Entity<Role>().HasKey(r => r.RoleId);
            modelBuilder.Entity<AppUser>().HasKey(u => u.UserId);
            modelBuilder.Entity<Game>().HasKey(g => g.GameId);
            modelBuilder.Entity<Inventory>().HasKey(i => i.InventoryId);
            modelBuilder.Entity<Order>().HasKey(o => o.OrderId);
            modelBuilder.Entity<OrderItem>().HasKey(oi => oi.OrderItemId);

            modelBuilder.Entity<Role>()
                .HasMany(r => r.AppUsers)
                .WithOne(u => u.Role)
                .HasForeignKey(u => u.RoleId);

            modelBuilder.Entity<Game>()
                .HasOne(g => g.Inventory)
                .WithOne(i => i.Game)
                .HasForeignKey<Inventory>(i => i.GameId);

            modelBuilder.Entity<Order>()
                .HasOne(o => o.AppUser)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.UserId);

            modelBuilder.Entity<OrderItem>()
                .HasOne(oi => oi.Order)
                .WithMany(o => o.OrderItems)
                .HasForeignKey(oi => oi.OrderId);

            modelBuilder.Entity<OrderItem>()
                .HasOne(oi => oi.Game)
                .WithMany(g => g.OrderItems)
                .HasForeignKey(oi => oi.GameId);
        }
    }
}