using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microproject.Entities;
using Microproject.Services;

namespace Microproject.Controllers;

public class ImageUploadDto
{
    // must be "file" in the multipart form-data
    public IFormFile file { get; set; } = default!;
}

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UploadsController : ControllerBase
{
    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/png", "image/jpeg", "image/webp", "image/gif"
    };

    private readonly IStorageService _storage;
    private readonly UserManager<AppUser> _users;

    public UploadsController(IStorageService storage, UserManager<AppUser> users)
    {
        _storage = storage;
        _users = users;
    }

    private Guid CurrentUserId()
    {
        var sub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("sub")?.Value;
        return Guid.Parse(sub!);
    }

    /// <summary>
    /// Generic image upload (used by Post composer). Returns { url, contentType, size }.
    /// </summary>
    /// <remarks>In Swagger: choose "form-data", key = <b>file</b>, type = "file".</remarks>
    [HttpPost("images")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(25_000_000)] // 25 MB
    public async Task<IActionResult> UploadImage([FromForm] ImageUploadDto dto, CancellationToken ct)
    {
        if (dto.file is null || dto.file.Length == 0)
            return BadRequest("file is required (form-data).");

        if (!AllowedContentTypes.Contains(dto.file.ContentType))
            return BadRequest("Only png/jpeg/webp/gif images are allowed.");

        var (url, contentType, size) = await _storage.SaveImageAsync(dto.file, ct);
        return Ok(new { url, contentType, size });
    }

    /// <summary>
    /// Uploads the current user's profile picture and updates their profile. Returns { url }.
    /// </summary>
    /// <remarks>In Swagger: choose "form-data", key = <b>file</b>, type = "file".</remarks>
    [HttpPost("profile-picture")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(5_000_000)] // 5 MB for avatars
    public async Task<IActionResult> UploadProfilePicture([FromForm] ImageUploadDto dto, CancellationToken ct)
    {
        if (dto.file is null || dto.file.Length == 0)
            return BadRequest("file is required (form-data).");

        if (!AllowedContentTypes.Contains(dto.file.ContentType))
            return BadRequest("Only png/jpeg/webp/gif images are allowed.");

        var (url, _, _) = await _storage.SaveImageAsync(dto.file, ct);

        // Update user
        var userId = CurrentUserId().ToString();
        var user = await _users.FindByIdAsync(userId);
        if (user is null) return Unauthorized();

        user.ProfilePictureUrl = url;
        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded) return BadRequest(result.Errors);

        return Ok(new { url });
    }
}