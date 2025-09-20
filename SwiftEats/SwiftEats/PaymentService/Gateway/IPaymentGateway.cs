using PaymentService.Gateway.Models;

namespace PaymentService.Gateway;

public interface IPaymentGateway
{
    Task<PaymentResult> ChargeAsync(PaymentRequest request, CancellationToken ct);
}
