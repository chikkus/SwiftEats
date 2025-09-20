using Microsoft.EntityFrameworkCore;
using OrderPublisher.Models;

namespace OrderPublisher.Data
{
    public class OutboxDbContext : DbContext
    {
        public OutboxDbContext(DbContextOptions<OutboxDbContext> options) : base(options) { }

        public DbSet<OutboxRecord> Outbox => Set<OutboxRecord>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<OutboxRecord>()
                .HasKey(o => o.Id);
            modelBuilder.Entity<OutboxRecord>()
                .HasIndex(o => new { o.Published });
        }
    }
}
