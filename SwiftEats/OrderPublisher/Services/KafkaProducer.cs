using Confluent.Kafka;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace OrderPublisher.Services
{
    public interface IKafkaProducer
    {
        Task ProduceAsync(string topic, string key, string value, string? eventType = null);
    }

    public class KafkaProducer : IKafkaProducer, IDisposable
    {
        private readonly IProducer<string, string> _producer;
        private readonly ILogger<KafkaProducer> _logger;

        public KafkaProducer(IConfiguration config, ILogger<KafkaProducer> logger)
        {
            _logger = logger;
            var kafkaSection = config.GetSection("Kafka");
            var bootstrap = kafkaSection["BootstrapServers"] ?? throw new ArgumentException("Kafka:BootstrapServers missing");
            var enableIdempotence = bool.TryParse(kafkaSection["EnableIdempotence"], out var e) ? e : true;
            var acksString = kafkaSection["Acks"] ?? "all";
            Acks? acksEnum = acksString.ToLowerInvariant() switch
            {
                "all" => Acks.All,
                "none" => Acks.None,
                "0" => Acks.None,
                "1" => Acks.Leader,
                _ => Acks.All
            };

            var producerConfig = new ProducerConfig
            {
                BootstrapServers = bootstrap,
                Acks = acksEnum,
                EnableIdempotence = enableIdempotence,
                LingerMs = 5,
                BatchSize = 32 * 1024,
                MessageSendMaxRetries = 5,
                RetryBackoffMs = 100
            };

            _producer = new ProducerBuilder<string, string>(producerConfig)
                .SetErrorHandler((_, e) => _logger.LogError("Kafka error: {Reason}", e.Reason))
                .Build();
        }

        public async Task ProduceAsync(string topic, string key, string value, string? eventType = null)
        {
            try
            {
                var message = new Message<string, string> { Key = key, Value = value };
                if (!string.IsNullOrWhiteSpace(eventType))
                {
                    message.Headers = new Headers
                    {
                        { "event_type", System.Text.Encoding.UTF8.GetBytes(eventType) }
                    };
                }
                var dr = await _producer.ProduceAsync(topic, message);
                _logger.LogDebug("Produced message to {TopicPartitionOffset}", dr.TopicPartitionOffset);
            }
            catch (ProduceException<string, string> ex)
            {
                _logger.LogError(ex, "Failed producing message: {Reason}", ex.Error.Reason);
                throw;
            }
        }

        public void Dispose()
        {
            _producer.Flush(TimeSpan.FromSeconds(5));
            _producer.Dispose();
        }
    }
}
