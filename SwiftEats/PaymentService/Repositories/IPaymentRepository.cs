using PaymentService.Models;

namespace PaymentService.Services;

public interface IPaymentRepository
{
    Task<Payment?> GetByOrderIdAsync(long orderId, CancellationToken ct);
    Task AddAsync(Payment payment, CancellationToken ct);
    Task UpdateAsync(Payment payment, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
