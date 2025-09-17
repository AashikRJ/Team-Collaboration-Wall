namespace Microproject.Services;
 
public interface IStorageService
{
    Task<(string url, string contentType, long sizeBytes)> SaveImageAsync(IFormFile file, CancellationToken ct = default);
}