using System.Security.Claims;
using ELearning.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProgressController : ControllerBase
{
    private readonly IProgressService _progressService;

    public ProgressController(IProgressService progressService)
    {
        _progressService = progressService;
    }

    private int GetCurrentUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());

    [HttpPost("complete/{lessonId:int}")]
    public async Task<IActionResult> CompleteLesson(int lessonId)
    {
        var userId = GetCurrentUserId();
        var progressPercent = await _progressService.MarkLessonAsCompletedAsync(userId, lessonId);
        return Ok(new { lessonId, progressPercent });
    }
}
