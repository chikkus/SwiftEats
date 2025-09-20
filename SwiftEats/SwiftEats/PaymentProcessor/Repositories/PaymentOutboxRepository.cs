using Microsoft.EntityFrameworkCore;
using PaymentProcessor.Data;
using PaymentProcessor.Models;

namespace PaymentProcessor.Repositories;

public class PaymentOutboxRepository : IPaymentOutboxRepository
{
    private readonly PaymentDbContext _ctx;
    public PaymentOutboxRepository(PaymentDbContext ctx) => _ctx = ctx;

    public async Task<List<PaymentOutbox>> GetUnpublishedBatchAsync(int batchSize, CancellationToken ct)
    {
        return await _ctx.PaymentOutbox
            .Where(o => !o.Published)
            .OrderBy(o => o.CreatedAt)
            .Take(batchSize)
            .ToListAsync(ct);
    }

    public async Task MarkPublishedAsync(IEnumerable<long> ids, CancellationToken ct)
    {
        var records = await _ctx.PaymentOutbox.Where(o => ids.Contains(o.Id)).ToListAsync(ct);
        var now = DateTime.UtcNow;
        foreach (var r in records)
        {
            r.Published = true;
            r.PublishedAt = now;
        }
        await _ctx.SaveChangesAsync(ct);
    }
}
