using Hornet.Infrastructure.Messaging.RabbitMQ;
using Hornet.Processor.Application.Handlers;

namespace Hornet.Processor;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly IRabbitMqConsumer _consumer;
    private readonly string _queueName;

    public Worker(ILogger<Worker> logger, IServiceScopeFactory serviceScopeFactory, IRabbitMqConsumer consumer, IConfiguration configuration)
    {
        _logger = logger;
        _serviceScopeFactory = serviceScopeFactory;
        _consumer = consumer;
        _queueName = configuration["RabbitMQ:QueueName"] ?? "hashes_queue";
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Hash Processor Worker started at: {time}", DateTimeOffset.UtcNow);

        await _consumer.ConsumeAsync(_queueName, async (message) => 
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var handler = scope.ServiceProvider.GetRequiredService<IHashMessageHandler>();
            await handler.HandleAsync(message, stoppingToken);
        }, stoppingToken);
    }
}
