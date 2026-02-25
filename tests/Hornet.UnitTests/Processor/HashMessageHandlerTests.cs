using Hornet.Processor.Application.Handler;
using Hornet.Contracts;
using Hornet.Domain.Entities;
using Hornet.Domain.Repositories;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Hornet.UnitTests.Processor;

public class HashMessageHandlerTests
{
    private readonly Mock<IHashRepository> _repoMock;
    private readonly Mock<ILogger<HashMessageHandler>> _loggerMock;
    private readonly HashMessageHandler _sut;

    public HashMessageHandlerTests()
    {
        _repoMock = new Mock<IHashRepository>();
        _loggerMock = new Mock<ILogger<HashMessageHandler>>();
        _sut = new HashMessageHandler(_repoMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task HandleAsync_ShouldMapMessageToRecordAndSave()
    {
        // Arrange
        var message = new HashMessage 
        { 
            Sha1 = "6798836511a2130761e05d2f623910c268a73a3c", 
            Date = new DateTime(2026, 02, 24) 
        };

        // Act
        await _sut.HandleAsync(message, CancellationToken.None);

        // Assert
        // Verify the repository was called with the EXACT same data
        _repoMock.Verify(r => r.SaveHashWithAggregateAsync(
            It.Is<HashRecord>(record => 
                record.Sha1 == message.Sha1 && 
                record.Date == message.Date), 
            It.IsAny<CancellationToken>()), 
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_WhenRepositoryFails_ShouldLogAndThrow()
    {
        // Arrange
        var message = new HashMessage { Sha1 = "error-hash", Date = DateTime.UtcNow };
        _repoMock.Setup(r => r.SaveHashWithAggregateAsync(It.IsAny<HashRecord>(), It.IsAny<CancellationToken>()))
                 .ThrowsAsync(new Exception("DB Connection Failed"));

        // Act & Assert
        // 1. Verify it throws the exception back (so RabbitMQ knows to Nack/DLQ)
        await Assert.ThrowsAsync<Exception>(() => _sut.HandleAsync(message, CancellationToken.None));

        // 2. Verify the error was logged
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Critical failure saving hash")),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }
}