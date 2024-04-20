using Microsoft.EntityFrameworkCore;
using UnitTestStyles.API.Models.Orders;

namespace UnitTestStyles.API.Models
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
    }
}