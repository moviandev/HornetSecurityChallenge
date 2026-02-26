using Hornet.Api.Application.Services;
using Hornet.Contracts;
using Hornet.Domain.Entities;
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
    public async Task GenerateAndPublishHashesAsync_ShouldPublishAllBatches()
    {
        await _sut.GenerateAndPublishHashesAsync();

        _publisherMock.Verify(x => x.PublishBatchAsync(
            It.IsAny<IEnumerable<HashMessage>>(),
            "test_queue"),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task GetDailyHashCountsAsync_ShouldFormatDatesCorrectly()
    {
        var mockData = new List<DailyHashCount>
        {
            new() { Date = new DateTime(2026, 02, 25), Count = 100 }
        };

        _repoMock.Setup(x => x.GetDailyCountsAsync()).ReturnsAsync(mockData);

        var result = (await _sut.GetDailyHashCountsAsync()).ToList();

        Assert.Single(result);
        Assert.Equal("2026-02-25", result[0].Date);
        Assert.Equal(100, result[0].Count);
    }
}