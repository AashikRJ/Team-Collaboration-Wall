using Microsoft.AspNetCore.Hosting;
 
namespace Microproject.Services;
 
public class LocalStorageService : IStorageService
{
    private readonly string _uploadsRoot;
    private readonly string _basePath;
    public LocalStorageService(IWebHostEnvironment env)
    {
        _uploadsRoot = Path.Combine(env.WebRootPath ?? "wwwroot", "uploads");
        Directory.CreateDirectory(_uploadsRoot);
        _basePath = "/uploads";
    }
 
    public async Task<(string url, string contentType, long sizeBytes)> SaveImageAsync(IFormFile file, CancellationToken ct = default)
    {
        if (file.Length == 0) throw new InvalidOperationException("Empty file.");
        var ext = Path.GetExtension(file.FileName);
        var name = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(_uploadsRoot, name);
 
        using (var fs = new FileStream(fullPath, FileMode.CreateNew))
        {
            await file.CopyToAsync(fs, ct);
        }
 
        var url = $"{_basePath}/{name}".Replace('\\','/');
        return (url, file.ContentType, file.Length);
    }
}