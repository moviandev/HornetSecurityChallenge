using Hornet.Contracts;
using Hornet.Domain.Entities;
using Hornet.Domain.Repositories;

namespace Hornet.Processor.Application.Handlers;

public class HashMessageHandler : IHashMessageHandler
{
    private readonly IHashRepository _repository;
    private readonly ILogger<HashMessageHandler> _logger;

    public HashMessageHandler(IHashRepository repository, ILogger<HashMessageHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task HandleAsync(HashMessage message, CancellationToken ct)
    {
        try 
        {
            var record = new HashRecord
            {
                Date = message.Date,
                Sha1 = message.Sha1
            };

            await _repository.SaveHashWithAggregateAsync(record, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Critical failure saving hash {sha1} to the database.", message.Sha1);
            throw; 
        }
    }
}
