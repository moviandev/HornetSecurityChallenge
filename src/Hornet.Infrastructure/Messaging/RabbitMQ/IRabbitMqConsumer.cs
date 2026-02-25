using Hornet.Contracts;

namespace Hornet.Infrastructure.Messaging.RabbitMQ;

public interface IRabbitMqConsumer
{
    Task ConsumeAsync(string queueName, Func<HashMessage, Task> onMessageReceived, CancellationToken cancellationToken);
}
