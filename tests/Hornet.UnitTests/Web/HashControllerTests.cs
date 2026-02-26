using Hornet.Api;
using Hornet.Api.Application.Services;
using Hornet.Contracts;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace Hornet.UnitTests.Web;

public class HashControllerTests
{
    private readonly Mock<IHashService> _serviceMock;
    private readonly HashController _sut;

    public HashControllerTests()
    {
        _serviceMock = new Mock<IHashService>();
        _sut = new HashController(_serviceMock.Object);
    }

    [Fact]
    public async Task Generate_ShouldReturnAccepted_AndInvokeService()
    {
        var result = await _sut.Generate();

        Assert.IsType<AcceptedResult>(result);
        _serviceMock.Verify(s => s.GenerateAndPublishHashesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetCounts_ShouldReturnOk_WithDataFromService()
    {
        var mockData = new List<DailyHashCountDto> 
        { 
            new() { Date = "2026-02-25", Count = 100 } 
        };
        _serviceMock.Setup(s => s.GetDailyHashCountsAsync()).ReturnsAsync(mockData);

        var result = await _sut.GetCounts();

        var okResult = Assert.IsType<OkObjectResult>(result);
        var hashesProperty = okResult.Value?.GetType().GetProperty("hashes")?.GetValue(okResult.Value);
        Assert.Equal(mockData, hashesProperty);
    }
}