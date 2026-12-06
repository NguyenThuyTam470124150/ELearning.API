using ELearning.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UploadController : ControllerBase
{
    private readonly IMediaService _mediaService;

    public UploadController(IMediaService mediaService)
    {
        _mediaService = mediaService;
    }

    [HttpPost]
    [RequestSizeLimit(104_857_600)] // 100MB
    public async Task<IActionResult> Upload(IFormFile file, [FromQuery] string folder = "general")
    {
        var url = await _mediaService.UploadFileAsync(file, folder, Request);
        return Ok(new { url, fileName = file.FileName, size = file.Length });
    }
}
