namespace Hornet.Api.Application.Services;

public interface IHashService
{
    Task GenerateAndPublishHashesAsync(int totalHashes, int batchSize);
    
    Task<IEnumerable<object>> GetDailyHashCountsAsync();
}
