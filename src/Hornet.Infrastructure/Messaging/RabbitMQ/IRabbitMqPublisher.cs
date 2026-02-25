using Hornet.Contracts;

namespace Hornet.Infrastructure.Messaging.RabbitMQ;

public interface IRabbitMqPublisher
{
    Task PublishBatchAsync(IEnumerable<HashMessage> messages, string queueName);
}
