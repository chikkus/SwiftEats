namespace PaymentService.Gateway.Models;

public record PaymentResult(bool Success, string? ExternalRef, string? FailureCode, string? FailureMessage);
