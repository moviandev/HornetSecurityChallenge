using Hornet.Contracts;

namespace Hornet.Processor.Application.Handler;

public interface IHashMessageHandler
{
    // This handler accepts the contract from the outside world (RabbitMQ)
    Task HandleAsync(HashMessage message, CancellationToken ct);
}
