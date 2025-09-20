namespace PaymentService.Gateway.Models;

public record PaymentRequest(long OrderId, decimal Amount, string Currency, string Method);
