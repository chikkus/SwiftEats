using PaymentService.Models;

namespace PaymentService.Services;

public interface IPaymentProcessor
{
    Task ProcessOrderCreatedAsync(OrderCreatedMessage message, CancellationToken ct);
}
