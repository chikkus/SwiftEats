using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OrderPublisher.Data;
using OrderPublisher.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OrderPublisher.Repositories
{
    public interface IOutboxRepository
    {
        Task<IReadOnlyList<OutboxRecord>> ClaimPendingAsync(int batchSize, int maxAttempts, CancellationToken ct);
        Task MarkPublishedAsync(long id, CancellationToken ct);
        Task IncrementAttemptAsync(long id, int attempt, TimeSpan? nextVisibleAfter, CancellationToken ct);
    }

    public class OutboxRepository : IOutboxRepository
    {
    private readonly string _connectionString;
    private readonly ILogger<OutboxRepository> _logger;
    private readonly OutboxDbContext _db;

        public OutboxRepository(IConfiguration configuration, ILogger<OutboxRepository> logger, OutboxDbContext db)
        {
            _connectionString = configuration.GetConnectionString("OrdersDatabase") ?? throw new ArgumentException("Connection string OrdersDatabase missing");
            _logger = logger;
            _db = db;
        }

        // Schema assumptions: outbox table with columns including attempts (int, default 0) and published bit
        // Add attempts column if not present: ALTER TABLE outbox ADD attempts INT NOT NULL DEFAULT 0;
        public async Task<IReadOnlyList<OutboxRecord>> ClaimPendingAsync(int batchSize, int maxAttempts, CancellationToken ct)
        {
            // NOTE: Pure EF fetch. This does NOT lock rows; multiple instances may fetch same rows.
            // For safe concurrency, a claim/lock column or raw SQL row locking is required.
            return await _db.Outbox
                .Where(o => !o.Published)
                .OrderBy(o => o.Id)
                .Take(batchSize)
                .AsNoTracking()
                .ToListAsync(ct);
        }

        public async Task MarkPublishedAsync(long id, CancellationToken ct)
        {
            var entity = await _db.Outbox.FirstOrDefaultAsync(o => o.Id == id, ct);
            if (entity == null) { _logger.LogWarning("Outbox {Id} not found to mark published", id); return; }
            entity.Published = true;
            entity.PublishedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }

        public async Task IncrementAttemptAsync(long id, int attempt, TimeSpan? nextVisibleAfter, CancellationToken ct)
        {
            var entity = await _db.Outbox.FirstOrDefaultAsync(o => o.Id == id, ct);
            if (entity == null) { _logger.LogWarning("Outbox {Id} not found to increment attempts", id); return; }
            await _db.SaveChangesAsync(ct);
        }
    }
}
