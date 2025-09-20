using Microsoft.EntityFrameworkCore;
using PaymentProcessor.Models;

namespace PaymentProcessor.Data;

public class PaymentDbContext : DbContext
{
    public PaymentDbContext(DbContextOptions<PaymentDbContext> options) : base(options) { }

    public DbSet<PaymentOutbox> PaymentOutbox => Set<PaymentOutbox>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PaymentOutbox>()
            .HasKey(p => p.Id);
        modelBuilder.Entity<PaymentOutbox>()
            .HasIndex(p => new { p.Published, p.CreatedAt });
    }
}
