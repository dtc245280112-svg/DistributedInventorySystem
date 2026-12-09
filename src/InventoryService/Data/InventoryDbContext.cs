using Microsoft.EntityFrameworkCore;

namespace InventoryService.Data;

public class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>().HasData(
            new Product { Id = "P001", Name = "Laptop Dell XPS 15", Price = 35000000, StockQuantity = 10 },
            new Product { Id = "P002", Name = "Bàn phím cơ Keychron K2", Price = 1850000, StockQuantity = 25 },
            new Product { Id = "P003", Name = "Chuột Logitech MX Master 3S", Price = 2400000, StockQuantity = 5 }
        );
    }
}