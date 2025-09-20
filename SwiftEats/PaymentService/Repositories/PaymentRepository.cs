using Microsoft.EntityFrameworkCore;
using PaymentService.Data;
using PaymentService.Models;

namespace PaymentService.Services;

public class PaymentRepository : IPaymentRepository
{
    private readonly PaymentDbContext _ctx;
    public PaymentRepository(PaymentDbContext ctx) => _ctx = ctx;

    public Task<Payment?> GetByOrderIdAsync(long orderId, CancellationToken ct) =>
        _ctx.Payments.FirstOrDefaultAsync(p => p.OrderId == orderId, ct);

    public async Task AddAsync(Payment payment, CancellationToken ct)
    {
        await _ctx.Payments.AddAsync(payment, ct);
    }

    public Task UpdateAsync(Payment payment, CancellationToken ct)
    {
        _ctx.Payments.Update(payment);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken ct) => _ctx.SaveChangesAsync(ct);
}
