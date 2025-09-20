namespace PaymentProcessor.Options;

public class OutboxOptions
{
    public int PollIntervalMs { get; set; } = 2000;
    public int BatchSize { get; set; } = 50;
    public int PublishRetryDelayMs { get; set; } = 1000;
    public int MaxPublishAttempts { get; set; } = 10; // future: persist attempt count
}
