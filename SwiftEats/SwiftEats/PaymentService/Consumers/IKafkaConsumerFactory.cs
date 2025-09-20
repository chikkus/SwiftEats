using Confluent.Kafka;
using Microsoft.Extensions.Options;
using PaymentService.Options;

namespace PaymentService.Consumers;

public interface IKafkaConsumerFactory
{
    IConsumer<string, string> Create();
}

public class KafkaConsumerFactory : IKafkaConsumerFactory
{
    private readonly KafkaOptions _options;
    public KafkaConsumerFactory(IOptions<KafkaOptions> options) => _options = options.Value;

    public IConsumer<string, string> Create()
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            GroupId = _options.ConsumerGroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false
        };
        return new ConsumerBuilder<string, string>(config).Build();
    }
}
