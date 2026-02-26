using System.Security.Cryptography;
using Hornet.Contracts;
using Hornet.Domain.Repositories;
using Hornet.Infrastructure.Messaging.RabbitMQ;

namespace Hornet.Api.Application.Services;

public class HashService : IHashService
{
    private readonly IRabbitMqPublisher _publisher;
    private readonly IHashRepository _repository;
    private readonly string _queueName;

    public HashService(
        IRabbitMqPublisher publisher, 
        IHashRepository repository, 
        IConfiguration configuration)
    {
        _publisher = publisher;
        _repository = repository;
        _queueName = configuration["RabbitMQ:QueueName"] ?? "hashes_queue";
    }

    public async Task GenerateAndPublishHashesAsync(int totalHashes, int batchSize)
    {
        var currentDate = DateTime.UtcNow.Date;
        var uniqueHashes = new HashSet<string>();

        while (uniqueHashes.Count < totalHashes)
            uniqueHashes.Add(GenerateRandomSha1());

        var batches = uniqueHashes
            .Chunk(batchSize)
            .Select(chunk => chunk.Select(sha1 => new HashMessage 
            { 
                Sha1 = sha1, 
                Date = currentDate 
            }).ToList())
            .ToList();

        var publishTasks = batches.Select(batch => _publisher.PublishBatchAsync(batch, _queueName));
        await Task.WhenAll(publishTasks);
    }

    public async Task<IEnumerable<DailyHashCountDto>> GetDailyHashCountsAsync()
    {
        var counts = await _repository.GetDailyCountsAsync();

        return counts.Select(x => new DailyHashCountDto
        {
            Date = x.Date.ToString("yyyy-MM-dd"),
            Count = x.Count
        });
    }

    private string GenerateRandomSha1()
    {
        var randomBytes = new byte[20];
        RandomNumberGenerator.Fill(randomBytes);
        return Convert.ToHexString(SHA1.HashData(randomBytes)).ToLowerInvariant();
    }
}
