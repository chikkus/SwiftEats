using Confluent.Kafka;
using Microsoft.Extensions.Options;
using PaymentProcessor.Options;

namespace PaymentProcessor.Services;

public interface IKafkaProducerFactory
{
    IProducer<string, string> Create();
}

public class KafkaProducerFactory : IKafkaProducerFactory
{
    private readonly KafkaOptions _options;
    public KafkaProducerFactory(IOptions<KafkaOptions> options) => _options = options.Value;

    public IProducer<string, string> Create()
    {
        var config = new ProducerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            ClientId = _options.ProducerClientId,
            EnableIdempotence = true,
            Acks = Acks.All
        };
        return new ProducerBuilder<string, string>(config).Build();
    }
}
