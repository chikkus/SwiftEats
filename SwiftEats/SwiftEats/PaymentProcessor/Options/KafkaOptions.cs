namespace PaymentProcessor.Options;

public class KafkaOptions
{
    public string BootstrapServers { get; set; } = string.Empty;
    public string PaymentTopic { get; set; } = "payment-events";
    public string ProducerClientId { get; set; } = "payment-outbox-publisher";
}
