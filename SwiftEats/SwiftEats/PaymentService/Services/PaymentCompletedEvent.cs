namespace PaymentService.Services;

public record PaymentCompletedEvent(string EventId, string EventType, DateTime OccurredAt, long OrderId, long PaymentId, decimal Amount, string Currency, string Method, string Status, string Producer = "payment-processor");
