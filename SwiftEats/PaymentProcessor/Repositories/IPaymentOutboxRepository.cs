using PaymentProcessor.Models;

namespace PaymentProcessor.Repositories;

public interface IPaymentOutboxRepository
{
    Task<List<PaymentOutbox>> GetUnpublishedBatchAsync(int batchSize, CancellationToken ct);
    Task MarkPublishedAsync(IEnumerable<long> ids, CancellationToken ct);
}
