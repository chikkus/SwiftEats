using PaymentService.Models;

namespace PaymentService.Services;

public interface IOutboxRepository
{
    Task AddAsync(PaymentOutbox record, CancellationToken ct);
}
