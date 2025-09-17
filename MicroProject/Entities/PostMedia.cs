using System;
 
namespace Microproject.Entities;
 
public class PostMedia
{
    public Guid Id { get; set; }
    public Guid PostId { get; set; }
    public Post Post { get; set; } = default!;
    public string Url { get; set; } = default!;
    public string? Caption { get; set; }
    public string ContentType { get; set; } = default!;
    public long SizeBytes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}