namespace PaymentService.Options;

public class KafkaOptions
{
    public string BootstrapServers { get; set; } = string.Empty;
    public string OrderTopic { get; set; } = "order-events";
    public string PaymentTopic { get; set; } = "payment-events";
    public string ConsumerGroupId { get; set; } = "payment-processor";
}
