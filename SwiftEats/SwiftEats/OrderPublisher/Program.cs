using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrderPublisher.Options;
using OrderPublisher.Repositories;
using OrderPublisher.Services;
using OrderPublisher.Data;
using Microsoft.EntityFrameworkCore;

var host = Host.CreateDefaultBuilder(args)
	.ConfigureAppConfiguration((ctx, cfg) =>
	{
		cfg.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
		   .AddEnvironmentVariables();
	})
	.ConfigureServices((ctx, services) =>
	{
	services.Configure<OutboxPublisherOptions>(ctx.Configuration.GetSection("OutboxPublisher"));
	var cs = ctx.Configuration.GetConnectionString("OrdersDatabase");
	services.AddDbContext<OutboxDbContext>(o => o.UseSqlServer(cs));
		services.AddSingleton<IKafkaProducer, KafkaProducer>();
		services.AddTransient<IOutboxRepository, OutboxRepository>();
		services.AddHostedService<OutboxPublisherService>();
	})
	.ConfigureLogging((ctx, logging) =>
	{
		logging.ClearProviders();
		logging.AddConsole();
	})
	.Build();

await host.RunAsync();
