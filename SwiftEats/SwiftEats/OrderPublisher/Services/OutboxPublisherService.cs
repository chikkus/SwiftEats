using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderPublisher.Options;
using OrderPublisher.Repositories;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OrderPublisher.Services
{
    public class OutboxPublisherService : BackgroundService
    {
        private readonly ILogger<OutboxPublisherService> _logger;
        private readonly IOutboxRepository _repository;
        private readonly IKafkaProducer _producer;
        private readonly OutboxPublisherOptions _options;
        private readonly string _topic;

        public OutboxPublisherService(
            ILogger<OutboxPublisherService> logger,
            IOutboxRepository repository,
            IKafkaProducer producer,
            IOptions<OutboxPublisherOptions> options,
            Microsoft.Extensions.Configuration.IConfiguration configuration)
        {
            _logger = logger;
            _repository = repository;
            _producer = producer;
            _options = options.Value;
            _topic = configuration.GetSection("Kafka")["Topic"] ?? "order-events";
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("OutboxPublisherService started");
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var records = await _repository.ClaimPendingAsync(_options.BatchSize, _options.MaxAttempts, stoppingToken);
                    if (records.Count == 0)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(_options.PollIntervalSeconds), stoppingToken);
                        continue;
                    }

                    foreach (var record in records)
                    {
                        if (stoppingToken.IsCancellationRequested) break;
                        try
                        {
                            await _producer.ProduceAsync(_topic, record.OrderId.ToString(), record.Payload, record.EventType);
                            await _repository.MarkPublishedAsync(record.Id, stoppingToken);
                            _logger.LogInformation("Published outbox id={Id} orderId={OrderId}", record.Id, record.OrderId);
                        }
                        catch (Exception ex)
                        {
                            var nextAttempt =  1;
                            await _repository.IncrementAttemptAsync(record.Id, nextAttempt, null, stoppingToken);
                            var delay = ComputeBackoff(nextAttempt, _options.BaseRetryDelayMilliseconds, _options.MaxRetryDelaySeconds * 1000);
                            _logger.LogWarning(ex, "Failed publishing outbox id={Id} attempt={Attempt} retryInMs={Delay}", record.Id, nextAttempt, delay);
                            // Sleep a short time before next message to avoid hot-looping; we don't block the whole batch extensively
                            await Task.Delay(50, stoppingToken);
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    // normal during shutdown
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unexpected error in publisher loop");
                    await Task.Delay(TimeSpan.FromSeconds(Math.Min(10, _options.PollIntervalSeconds)), stoppingToken);
                }
            }
            _logger.LogInformation("OutboxPublisherService stopping");
        }

        private static int ComputeBackoff(int attempt, int baseMs, int maxMs)
        {
            var jitter = Random.Shared.NextDouble() * 0.25 + 0.75; // 0.75 - 1.0 range
            var exp = baseMs * Math.Pow(2, attempt - 1);
            var delay = (int)Math.Min(maxMs, exp * jitter);
            return delay;
        }
    }
}
