using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentService.Options;
using PaymentService.Gateway.Models;

namespace PaymentService.Gateway;

public class MockPaymentGateway : IPaymentGateway
{
    private readonly ILogger<MockPaymentGateway> _logger;
    private readonly PaymentGatewayOptions _options;
    private readonly Random _random = new();

    public MockPaymentGateway(ILogger<MockPaymentGateway> logger, IOptions<PaymentGatewayOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    public async Task<PaymentResult> ChargeAsync(PaymentRequest request, CancellationToken ct)
    {
        int latency = _random.Next(_options.MinLatencyMs, _options.MaxLatencyMs + 1);
        await Task.Delay(latency, ct);

        double roll = _options.Deterministic
            ? (Math.Abs(request.OrderId.GetHashCode()) % 100) / 100.0
            : _random.NextDouble();

        bool success = roll < _options.SuccessRate;
        if (success)
        {
            var ext = $"PAY-{request.OrderId}-{Guid.NewGuid():N}";
            _logger.LogInformation("Mock payment success for Order {OrderId} extRef {Ext}", request.OrderId, ext);
            return new PaymentResult(true, ext, null, null);
        }
        _logger.LogWarning("Mock payment failed for Order {OrderId}", request.OrderId);
        return new PaymentResult(false, null, "DECLINED", "Card declined");
    }
}
