namespace OrderPublisher.Options
{
    public class OutboxPublisherOptions
    {
        public int PollIntervalSeconds { get; set; } = 5;
        public int BatchSize { get; set; } = 50;
        public int MaxAttempts { get; set; } = 5;
        public int BaseRetryDelayMilliseconds { get; set; } = 500; // initial backoff
        public int MaxRetryDelaySeconds { get; set; } = 60; // cap for backoff
    }
}
