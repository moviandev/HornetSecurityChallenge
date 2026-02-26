using Hornet.Contracts;

namespace Hornet.Api.Application.Services;

public interface IHashService
{
    Task GenerateAndPublishHashesAsync();
    
    Task<IEnumerable<DailyHashCountDto>> GetDailyHashCountsAsync();
}
