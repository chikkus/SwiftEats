namespace PaymentService.Options;

public class PaymentGatewayOptions
{
    public double SuccessRate { get; set; } = 0.9;
    public int MinLatencyMs { get; set; } = 100;
    public int MaxLatencyMs { get; set; } = 500;
    public bool Deterministic { get; set; } = true;
}
