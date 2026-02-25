using Hornet.Api.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Hornet.Api;

[ApiController]
[Route("Hashes")]
public class HashController : ControllerBase
{
    private readonly IHashService _hashService;

    public HashController(IHashService hashService)
    {
        _hashService = hashService;
    }

    [HttpPost]
    public async Task<IActionResult> Generate()
    {
        await _hashService.GenerateAndPublishHashesAsync(40000, 4000);
        return Accepted(new { message = "Hash generation process successfully queued." });
    }

    [HttpGet]
    public async Task<IActionResult> GetCounts()
    {
        var results = await _hashService.GetDailyHashCountsAsync();
        return Ok(new { hashes = results });
    }
}
