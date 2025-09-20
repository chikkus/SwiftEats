namespace PaymentService.Services;

public record OrderCreatedMessage(long OrderId, long CustomerId, decimal TotalAmount, string PaymentMethod, string Currency = "USD");
