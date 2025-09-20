using Confluent.Kafka;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PaymentService.Options;
using PaymentService.Services;
using System.Text;
using System.Text.Json;

namespace PaymentService.Consumers;

public class OrderCreatedConsumerService : BackgroundService
{
    private readonly IKafkaConsumerFactory _factory;
    private readonly ILogger<OrderCreatedConsumerService> _logger;
    private readonly IPaymentProcessor _processor;
    private readonly KafkaOptions _options;

    public OrderCreatedConsumerService(IKafkaConsumerFactory factory, ILogger<OrderCreatedConsumerService> logger, IPaymentProcessor processor, IOptions<KafkaOptions> options)
    {
        _factory = factory;
        _logger = logger;
        _processor = processor;
        _options = options.Value;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return Task.Run(() => ConsumeLoop(stoppingToken), stoppingToken);
    }

    private void ConsumeLoop(CancellationToken ct)
    {
        using var consumer = _factory.Create();
        consumer.Subscribe(_options.OrderTopic);
        _logger.LogInformation("Subscribed to topic {Topic}", _options.OrderTopic);
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var cr = consumer.Consume(ct);
                if (cr == null) continue;
                var msg = cr.Message.Value;
                if (string.IsNullOrWhiteSpace(msg)) continue;

                var headers = cr.Message.Headers;
                string eventType = "";

                if (headers != null && headers.TryGetLastBytes("event_type", out var headerValue))
                {
                    eventType = Encoding.UTF8.GetString(headerValue);
                }

                if (eventType != "OrderCreated")
                {
                    consumer.Commit(cr);
                    continue;
                }


                OrderCreatedMessage? orderEvt = null;
                try
                {
                    using var json = JsonDocument.Parse(msg);
                    var root = json.RootElement;
                    var orderId = root.GetProperty("order_id").GetInt64();
                    var customerId = root.TryGetProperty("customer_id", out var cust) ? cust.GetInt64() : 0;
                    var total = root.TryGetProperty("total_amount", out var tot) ? tot.GetDecimal() : 0m;
                    var method = root.TryGetProperty("payment_method", out var pm) ? pm.GetString() ?? "Unknown" : "Unknown";
                    orderEvt = new OrderCreatedMessage(orderId, customerId, total, method);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to parse OrderCreated event");
                    consumer.Commit(cr); // avoid poison pill blocking
                    continue;
                }

                _processor.ProcessOrderCreatedAsync(orderEvt!, ct).GetAwaiter().GetResult();
                consumer.Commit(cr);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error consuming OrderCreated events");
                // brief delay to avoid tight failure loop
                Task.Delay(1000, ct).GetAwaiter().GetResult();
            }
        }
        consumer.Close();
    }
}
