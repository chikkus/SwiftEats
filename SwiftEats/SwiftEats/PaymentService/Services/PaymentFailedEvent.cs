namespace PaymentService.Services;

public record PaymentFailedEvent(string EventId, string EventType, DateTime OccurredAt, long OrderId, long PaymentId, decimal Amount, string Currency, string Method, string Status, string FailureCode, string FailureMessage, string Producer = "payment-processor");
