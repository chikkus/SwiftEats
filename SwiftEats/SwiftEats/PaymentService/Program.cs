using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using PaymentService.Data;
using PaymentService.Options;
using PaymentService.Services;
using PaymentService.Gateway;
using PaymentService.Consumers;

// Production-grade console host with DI, configuration, graceful shutdown.
var builder = Host.CreateApplicationBuilder(args);

builder.Configuration
	.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
	.AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")}.json", optional: true)
	.AddEnvironmentVariables();

builder.Services.Configure<KafkaOptions>(builder.Configuration.GetSection("Kafka"));
builder.Services.Configure<PaymentGatewayOptions>(builder.Configuration.GetSection("PaymentGateway"));
builder.Services.Configure<OutboxOptions>(builder.Configuration.GetSection("Outbox"));

// DbContext (reuse main connection string for payments; can be separated later)
var connStr = builder.Configuration.GetConnectionString("DefaultConnection")
			  ?? builder.Configuration.GetValue<string>("ConnectionStrings:DefaultConnection")
			  ?? throw new InvalidOperationException("Missing DefaultConnection connection string");

builder.Services.AddDbContext<PaymentDbContext>(options =>
{
	options.UseSqlServer(connStr);
});

// Repositories & Services
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IOutboxRepository, OutboxRepository>();
builder.Services.AddScoped<IPaymentProcessor, PaymentProcessor>();
builder.Services.AddSingleton<IPaymentGateway, MockPaymentGateway>();
builder.Services.AddSingleton<IEventSerializer, SystemTextJsonEventSerializer>();
builder.Services.AddSingleton<IKafkaConsumerFactory, KafkaConsumerFactory>();
builder.Services.AddHostedService<OrderCreatedConsumerService>();

var host = builder.Build();

await host.RunAsync();
