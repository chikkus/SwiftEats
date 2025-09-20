using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PaymentService.Data;
using PaymentService.Gateway;
using PaymentService.Gateway.Models;
using PaymentService.Models;

namespace PaymentService.Services;

public class PaymentProcessor : IPaymentProcessor
{
    private readonly PaymentDbContext _ctx;
    private readonly IPaymentRepository _payments;
    private readonly IOutboxRepository _outbox;
    private readonly IPaymentGateway _gateway;
    private readonly IEventSerializer _serializer;
    private readonly ILogger<PaymentProcessor> _logger;

    public PaymentProcessor(PaymentDbContext ctx, IPaymentRepository payments, IOutboxRepository outbox, IPaymentGateway gateway, IEventSerializer serializer, ILogger<PaymentProcessor> logger)
    {
        _ctx = ctx;
        _payments = payments;
        _outbox = outbox;
        _gateway = gateway;
        _serializer = serializer;
        _logger = logger;
    }

    public async Task ProcessOrderCreatedAsync(OrderCreatedMessage message, CancellationToken ct)
    {
        // Idempotency: check existing payment
        var existing = await _payments.GetByOrderIdAsync(message.OrderId, ct);
        if (existing != null && (existing.Status == "COMPLETED" || existing.Status == "FAILED"))
        {
            _logger.LogInformation("Payment already processed for Order {OrderId} status {Status}", message.OrderId, existing.Status);
            return; // idempotent no-op
        }

        using var tx = await _ctx.Database.BeginTransactionAsync(ct);

        Payment payment;
        if (existing == null)
        {
            payment = new Payment
            {
                OrderId = message.OrderId,
                Amount = message.TotalAmount,
                Currency = message.Currency,
                PaymentMethod = message.PaymentMethod,
                Status = "PENDING",
                CreatedAt = DateTime.UtcNow
            };
            await _payments.AddAsync(payment, ct);
            await _payments.SaveChangesAsync(ct); // get identity
        }
        else
        {
            payment = existing;
        }

        // Invoke gateway
        var result = await _gateway.ChargeAsync(new PaymentRequest(message.OrderId, message.TotalAmount, message.Currency, message.PaymentMethod), ct);

        payment.Status = result.Success ? "COMPLETED" : "FAILED";
        payment.ExternalRef = result.ExternalRef;
        payment.FailureCode = result.FailureCode;
        payment.FailureMessage = result.FailureMessage;
        payment.UpdatedAt = DateTime.UtcNow;
        await _payments.UpdateAsync(payment, ct);

        // Build event
        if (result.Success)
        {
            var evt = new PaymentCompletedEvent(Guid.NewGuid().ToString(), "PaymentCompleted", DateTime.UtcNow, payment.OrderId, payment.Id, payment.Amount, payment.Currency, payment.PaymentMethod, payment.Status);
            await _outbox.AddAsync(new PaymentOutbox
            {
                PaymentId = payment.Id,
                OrderId = payment.OrderId,
                EventType = evt.EventType,
                Payload = _serializer.Serialize(evt),
                Published = false,
                CreatedAt = DateTime.UtcNow
            }, ct);
        }
        else
        {
            var evt = new PaymentFailedEvent(Guid.NewGuid().ToString(), "PaymentFailed", DateTime.UtcNow, payment.OrderId, payment.Id, payment.Amount, payment.Currency, payment.PaymentMethod, payment.Status, payment.FailureCode ?? "UNKNOWN", payment.FailureMessage ?? "Failure");
            await _outbox.AddAsync(new PaymentOutbox
            {
                PaymentId = payment.Id,
                OrderId = payment.OrderId,
                EventType = evt.EventType,
                Payload = _serializer.Serialize(evt),
                Published = false,
                CreatedAt = DateTime.UtcNow
            }, ct);
        }

        await _payments.SaveChangesAsync(ct); // persists payment + outbox row
        await tx.CommitAsync(ct);
        _logger.LogInformation("Processed payment for Order {OrderId} status {Status}", payment.OrderId, payment.Status);
    }
}
