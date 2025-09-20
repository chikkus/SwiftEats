using PaymentService.Data;
using PaymentService.Models;

namespace PaymentService.Services;

public class OutboxRepository : IOutboxRepository
{
    private readonly PaymentDbContext _ctx;
    public OutboxRepository(PaymentDbContext ctx) => _ctx = ctx;

    public Task AddAsync(PaymentOutbox record, CancellationToken ct)
    {
        _ctx.PaymentOutbox.Add(record);
        return Task.CompletedTask;
    }
}
