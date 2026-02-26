using System.Text;
using System.Text.Json;
using System.Threading.Channels;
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
    private readonly ILogger<RabbitMqConsumer> _logger;
    private const int DegreeOfParallelism = 4;

    public RabbitMqConsumer(IConfiguration configuration, ILogger<RabbitMqConsumer> logger)
    {
        _factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQ:Host"] ?? "localhost",
        };
        _logger = logger;
    }

    public async Task ConsumeAsync(
        string queueName,
        Func<HashMessage, Task> onMessageReceived,
        CancellationToken cancellationToken)
    {
        _connection = await _factory.CreateConnectionAsync(cancellationToken);
        _channel = await _connection.CreateChannelAsync(null, cancellationToken);

        await DeclareTopologyAsync(queueName, cancellationToken);

        await _channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: DegreeOfParallelism,
            global: false,
            cancellationToken: cancellationToken);

        var workChannel = Channel.CreateBounded<(HashMessage Message, ulong DeliveryTag)>(
            new BoundedChannelOptions(DegreeOfParallelism)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleWriter = true,
                SingleReader = false
            });

        // Start worker tasks BEFORE consuming
        var workers = Enumerable
            .Range(0, DegreeOfParallelism)
            .Select(_ => Task.Factory.StartNew(
                () => WorkerLoopAsync(workChannel.Reader, onMessageReceived, cancellationToken),
                cancellationToken,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default))
            .Select(t => t.Unwrap())
            .ToArray();

        var consumer = new AsyncEventingBasicConsumer(_channel);

        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var message = JsonSerializer.Deserialize<HashMessage>(Encoding.UTF8.GetString(body));

                if (message is null)
                {
                    _logger.LogWarning("Received null/undeserializable message at tag {Tag}, nacking.", ea.DeliveryTag);
                    await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
                    return;
                }
                
                await workChannel.Writer.WriteAsync((message, ea.DeliveryTag), cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to enqueue message {Tag}.", ea.DeliveryTag);
                await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
            }
        };

        await _channel.BasicConsumeAsync(
            queue: queueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken);

        try
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Graceful shutdown: stop accepting new messages
            workChannel.Writer.Complete();
        }

        // Wait for in-flight messages to finish before disposing
        await Task.WhenAll(workers);
    }

    private async Task WorkerLoopAsync(
        ChannelReader<(HashMessage Message, ulong DeliveryTag)> reader,
        Func<HashMessage, Task> onMessageReceived,
        CancellationToken cancellationToken)
    {
        await foreach (var (message, deliveryTag) in reader.ReadAllAsync(cancellationToken))
        {
            try
            {
                await onMessageReceived(message);
                await _channel!.BasicAckAsync(deliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process message {Tag}. Sending to DLQ.", deliveryTag);
                await _channel!.BasicNackAsync(deliveryTag, multiple: false, requeue: false);
            }
        }
    }

    private async Task DeclareTopologyAsync(string queueName, CancellationToken cancellationToken)
    {
        var dlxName = $"{queueName}_dlx";
        var dlqName = $"{queueName}_error";

        await _channel!.ExchangeDeclareAsync(dlxName, ExchangeType.Direct, durable: true);
        await _channel.QueueDeclareAsync(dlqName, durable: true, exclusive: false, autoDelete: false);
        await _channel.QueueBindAsync(dlqName, dlxName, "dead-letter");

        var args = new Dictionary<string, object?>
        {
            { "x-dead-letter-exchange", dlxName },
            { "x-dead-letter-routing-key", "dead-letter" }
        };

        await _channel.QueueDeclareAsync(
            queue: queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: args,
            cancellationToken: cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null) await _channel.DisposeAsync();
        if (_connection is not null) await _connection.DisposeAsync();
    }
}