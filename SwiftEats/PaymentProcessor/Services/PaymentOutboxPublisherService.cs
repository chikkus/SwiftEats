using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentProcessor.Options;
using PaymentProcessor.Repositories;
using Confluent.Kafka;

namespace PaymentProcessor.Services;

public class PaymentOutboxPublisherService : BackgroundService
{
    private readonly ILogger<PaymentOutboxPublisherService> _logger;
    private readonly IKafkaProducerFactory _producerFactory;
    private readonly IPaymentOutboxRepository _repo;
    private readonly KafkaOptions _kafka;
    private readonly OutboxOptions _outbox;

    public PaymentOutboxPublisherService(ILogger<PaymentOutboxPublisherService> logger, IKafkaProducerFactory producerFactory, IPaymentOutboxRepository repo, IOptions<KafkaOptions> kafka, IOptions<OutboxOptions> outbox)
    {
        _logger = logger;
        _producerFactory = producerFactory;
        _repo = repo;
        _kafka = kafka.Value;
        _outbox = outbox.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("PaymentOutboxPublisherService started");
        using var producer = _producerFactory.Create();
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var batch = await _repo.GetUnpublishedBatchAsync(_outbox.BatchSize, stoppingToken);
                if (batch.Count == 0)
                {
                    await Task.Delay(_outbox.PollIntervalMs, stoppingToken);
                    continue;
                }

                foreach (var record in batch)
                {
                    try
                    {
                        var msg = new Message<string, string>
                        {
                            Key = record.OrderId.ToString(),
                            Value = record.Payload,
                            Headers = new Headers
                            {
                                { "event_type", System.Text.Encoding.UTF8.GetBytes(record.EventType) },
                                { "payment_id", System.Text.Encoding.UTF8.GetBytes(record.PaymentId.ToString()) }
                            }
                        };
                        var dr = await producer.ProduceAsync(_kafka.PaymentTopic, msg, stoppingToken);
                        _logger.LogInformation("Published payment event {EventType} for Order {OrderId} to {Topic} @ {Offset}", record.EventType, record.OrderId, dr.Topic, dr.TopicPartitionOffset);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to publish outbox record {Id}", record.Id);
                        // stop publishing remaining batch to avoid partial marking; break to retry later
                        batch = new();
                        break;
                    }
                }

                if (batch.Count > 0)
                {
                    await _repo.MarkPublishedAsync(batch.Select(b => b.Id).ToList(), stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in outbox publisher loop");
                await Task.Delay(_outbox.PublishRetryDelayMs, stoppingToken);
            }
        }
        producer.Flush(TimeSpan.FromSeconds(5));
        _logger.LogInformation("PaymentOutboxPublisherService stopping");
    }
}
