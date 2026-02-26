using System.Security.Cryptography;
using Hornet.Contracts;
using Hornet.Domain.Repositories;
using Hornet.Infrastructure.Messaging.RabbitMQ;

namespace Hornet.Api.Application.Services;

public class HashService : IHashService
{
    private const int TotalHashes = 40_000;
    private const int BatchSize = 1_000;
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

    public async Task GenerateAndPublishHashesAsync()
    {
        var currentDate = DateTime.UtcNow.Date;

        var messages = Enumerable.Range(0, TotalHashes)
            .Select(_ => new HashMessage 
            { 
                Sha1 = GenerateRandomSha1(), 
                Date = currentDate 
            })
            .Chunk(BatchSize)
            .ToList();

        var publishTasks = messages.Select(batch => _publisher.PublishBatchAsync(batch, _queueName));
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

    private static string GenerateRandomSha1()
    {
        var bytes = new byte[20];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
