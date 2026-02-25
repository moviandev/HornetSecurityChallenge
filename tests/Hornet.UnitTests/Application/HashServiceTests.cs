using Hornet.Api.Application.Services;
using Hornet.Contracts;
using Hornet.Domain.Repositories;
using Hornet.Infrastructure.Messaging.RabbitMQ;
using Microsoft.Extensions.Configuration;
using Moq;
using Xunit;

namespace Hornet.UnitTests.Application;

public class HashServiceTests
{
    private readonly Mock<IRabbitMqPublisher> _publisherMock;
    private readonly Mock<IHashRepository> _repoMock;
    private readonly Mock<IConfiguration> _configMock;
    private readonly HashService _sut;

    public HashServiceTests()
    {
        _publisherMock = new Mock<IRabbitMqPublisher>();
        _repoMock = new Mock<IHashRepository>();
        _configMock = new Mock<IConfiguration>();
        _configMock.Setup(x => x["RabbitMQ:QueueName"]).Returns("test_queue");
        _sut = new HashService(_publisherMock.Object, _repoMock.Object, _configMock.Object);
    }

    [Fact]
    public async Task GenerateAndPublishHashesAsync_ShouldChunkCorrectly()
    {
        // Arrange
        int totalHashes = 10;
        int batchSize = 5; // We expect exactly 2 batches (10 / 5 = 2)

        // Act
        await _sut.GenerateAndPublishHashesAsync(totalHashes, batchSize);

        // Assert
        // Verified that PublishBatchAsync was called twice
        _publisherMock.Verify(x => x.PublishBatchAsync(
            It.Is<List<HashMessage>>(list => list.Count == batchSize), 
            "test_queue"), 
            Times.Exactly(2));
    }

    [Fact]
    public async Task GetDailyHashCountsAsync_ShouldFormatDatesCorrectly()
    {
        // Arrange
        var mockData = new List<Domain.Entities.DailyHashCount>
        {
            new() { Date = new DateTime(2026, 02, 25), Count = 100 }
        };
        _repoMock.Setup(x => x.GetDailyCountsAsync()).ReturnsAsync(mockData);

        // Act
        var result = await _sut.GetDailyHashCountsAsync();

        // Assert
        var first = result.First();
        var dateProp = first.GetType().GetProperty("date")?.GetValue(first, null);
        Assert.Equal("2026-02-25", dateProp);
    }
}