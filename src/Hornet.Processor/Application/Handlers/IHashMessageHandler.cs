using Hornet.Contracts;

namespace Hornet.Processor.Application.Handlers;

public interface IHashMessageHandler
{
    Task HandleAsync(HashMessage message, CancellationToken ct);
}
