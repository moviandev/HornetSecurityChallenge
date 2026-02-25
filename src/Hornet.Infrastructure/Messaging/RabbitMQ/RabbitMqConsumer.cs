using System.Text;
using System.Text.Json;
using Hornet.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Hornet.Infrastructure.Messaging.RabbitMQ;

public class RabbitMqConsumer : IRabbitMqConsumer, IAsyncDisposable
{
    private readonly ConnectionFactory _factory;
    private IConnection? _connection;
    private IChannel? _channel;
    private readonly SemaphoreSlim _semaphore = new(4, 4);
    private readonly ILogger<RabbitMqConsumer> _logger;

    public RabbitMqConsumer(IConfiguration configuration, ILogger<RabbitMqConsumer> logger)
    {
        _factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQ:Host"] ?? "localhost",
        };
        _logger = logger;
    }

    public async Task ConsumeAsync(string queueName, Func<HashMessage, Task> onMessageReceived, CancellationToken cancellationToken)
    {
        _connection = await _factory.CreateConnectionAsync(cancellationToken);
        _channel = await _connection.CreateChannelAsync(null, cancellationToken);

        var dlxName = $"{queueName}_dlx";
        var dlqName = $"{queueName}_error";

        await _channel.ExchangeDeclareAsync(dlxName, ExchangeType.Direct, durable: true);
        await _channel.QueueDeclareAsync(dlqName, durable: true, exclusive: false, autoDelete: false);
        await _channel.QueueBindAsync(dlqName, dlxName, "dead-letter");

        var args = new Dictionary<string, object?>
        {
            { "x-dead-letter-exchange", dlxName },
            { "x-dead-letter-routing-key", "dead-letter" }
        };

        await _channel.QueueDeclareAsync(queue: queueName, durable: true, exclusive: false, autoDelete: false, arguments: args, cancellationToken: cancellationToken);

        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 4, global: false, cancellationToken: cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);

        consumer.ReceivedAsync += async (model, ea) =>
        {
            await _semaphore.WaitAsync(cancellationToken);

            _ = Task.Run(async () =>
            {
                try
                {
                    var body = ea.Body.ToArray();
                    var messageJson = Encoding.UTF8.GetString(body);
                    var message = JsonSerializer.Deserialize<HashMessage>(messageJson);

                    if (message != null)
                    {
                        await onMessageReceived(message);
                    }

                    await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Permanent failure for message {Tag}. Moving to DLQ.", ea.DeliveryTag);
                    await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: cancellationToken);
                }
                finally
                {
                    _semaphore.Release();
                }
            }, cancellationToken);
        };

        await _channel.BasicConsumeAsync(queue: queueName, autoAck: false, consumer: consumer, cancellationToken: cancellationToken);
        await Task.Delay(Timeout.Infinite, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        _semaphore.Dispose();
        if (_channel is not null) await _channel.DisposeAsync();
        if (_connection is not null) await _connection.DisposeAsync();
    }
}