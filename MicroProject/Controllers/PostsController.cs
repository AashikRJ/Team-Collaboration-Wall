using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microproject.Data;
using Microproject.DTO;
using Microproject.Services;

namespace Microproject.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PostsController : ControllerBase
{
    private readonly IPostService _posts;
    private readonly AppDbContext _db;

    public PostsController(IPostService posts, AppDbContext db)
    {
        _posts = posts;
        _db = db;
    }

    private Guid CurrentUserId()
    {
        var sub = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
               ?? User.FindFirst("sub")?.Value;
        return Guid.Parse(sub!);
    }

    private bool IsElevated() => User.IsInRole("Manager") || User.IsInRole("Admin");

    // ---------------------- Create ----------------------
    [HttpPost]
    public async Task<ActionResult<PostDto>> Create(PostCreateDto dto, CancellationToken ct = default)
    {
        var result = await _posts.CreateAsync(CurrentUserId(), dto, ct);
        return Ok(result);
    }

    // ---------------------- Get by Id ----------------------
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PostDto>> Get(Guid id, CancellationToken ct = default)
    {
        var result = await _posts.GetAsync(id, CurrentUserId(), ct);
        return result is null ? NotFound() : Ok(result);
    }

    // ---------------------- Query feed ----------------------
    [HttpGet]
    public async Task<ActionResult<object>> Query(
        [FromQuery] Guid? departmentId,
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (page <= 0) page = 1;
        if (pageSize <= 0) pageSize = 20;

        var (items, total) =
            await _posts.QueryAsync(CurrentUserId(), departmentId, q, page, pageSize, ct);

        return Ok(new { total, page, pageSize, items });
    }

    // ---------------------- Update (owner or elevated) ----------------------
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<PostDto>> Update(Guid id, PostUpdateDto dto, CancellationToken ct = default)
    {
        try
        {
            var updated = await _posts.UpdateAsync(id, CurrentUserId(), dto, IsElevated(), ct);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    // ---------------------- Delete (owner or elevated) ----------------------
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct = default)
    {
        try
        {
            var ok = await _posts.DeleteAsync(id, CurrentUserId(), IsElevated(), ct);
            return ok ? NoContent() : NotFound();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    // ====================== Archive APIs (owner only) ======================

    // List current user's archived posts
    [HttpGet("archived")]
    public async Task<IActionResult> GetArchived(CancellationToken ct = default)
    {
        var userId = CurrentUserId();

        var posts = await _db.Posts
            .AsNoTracking()
            .Include(p => p.Author)
            .Include(p => p.Media)
            .Where(p => p.AuthorId == userId && p.IsArchived)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new PostDto(
                p.Id,
                p.Title,
                p.Content,
                p.Author!.DisplayName,
                p.AuthorId,
                p.Author.ProfilePictureUrl,
                p.Status.ToString(),
                p.IsPinned,
                p.IsArchived,
                p.Visibility.ToString(),
                p.DepartmentId,
                p.CreatedAt,
                p.UpdatedAt,
                p.Media.Select(m => new MediaItemDto(m.Url, m.Caption)).ToList()
            ))
            .ToListAsync(ct);

        return Ok(posts);
    }

    // Archive a post (only the author can archive/unarchive their post)
    [HttpPost("{id:guid}/archive")]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct = default)
    {
        var userId = CurrentUserId();

        var post = await _db.Posts.FirstOrDefaultAsync(p => p.Id == id && p.AuthorId == userId, ct);
        if (post is null) return NotFound();

        if (!post.IsArchived)
        {
            post.IsArchived = true;
            post.UpdatedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(ct);
        }

        return NoContent();
    }

    // Unarchive a post (only the author)
    [HttpPost("{id:guid}/unarchive")]
    public async Task<IActionResult> Unarchive(Guid id, CancellationToken ct = default)
    {
        var userId = CurrentUserId();

        var post = await _db.Posts.FirstOrDefaultAsync(p => p.Id == id && p.AuthorId == userId, ct);
        if (post is null) return NotFound();

        if (post.IsArchived)
        {
            post.IsArchived = false;
            post.UpdatedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(ct);
        }

        return NoContent();
    }
}