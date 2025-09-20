using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PaymentProcessor.Data;
using PaymentProcessor.Options;
using PaymentProcessor.Repositories;
using PaymentProcessor.Services;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration
	.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
	.AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")}.json", optional: true)
	.AddEnvironmentVariables();

builder.Services.Configure<KafkaOptions>(builder.Configuration.GetSection("Kafka"));
builder.Services.Configure<OutboxOptions>(builder.Configuration.GetSection("Outbox"));

var connStr = builder.Configuration.GetConnectionString("DefaultConnection")
			  ?? builder.Configuration.GetValue<string>("ConnectionStrings:DefaultConnection")
			  ?? throw new InvalidOperationException("Missing DefaultConnection connection string");

builder.Services.AddDbContext<PaymentDbContext>(o => o.UseSqlServer(connStr));

builder.Services.AddScoped<IPaymentOutboxRepository, PaymentOutboxRepository>();
builder.Services.AddSingleton<IKafkaProducerFactory, KafkaProducerFactory>();
builder.Services.AddSingleton<IEventSerializer, SystemTextJsonEventSerializer>();
builder.Services.AddHostedService<PaymentOutboxPublisherService>();

var host = builder.Build();
await host.RunAsync();
