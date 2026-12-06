using System.Security.Claims;
using ELearning.API.Data;
using ELearning.API.Models.DTOs;
using ELearning.API.Models.Entities;
using ELearning.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IJwtService _jwtService;

    public AuthController(ApplicationDbContext context, IJwtService jwtService)
    {
        _context = context;
        _jwtService = jwtService;
    }

    private int GetCurrentUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException());

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await _context.Users.AnyAsync(u => u.Email == email))
            return BadRequest(new { message = "Email này đã được sử dụng." });

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = "Student",
            AvatarUrl = $"https://ui-avatars.com/api/?name={Uri.EscapeDataString(dto.FullName.Trim())}&background=2563eb&color=fff"
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var tokens = await _jwtService.GenerateTokensAsync(user);
        return StatusCode(201, tokens);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            return Unauthorized(new { message = "Email hoặc mật khẩu không chính xác." });

        if (!user.IsActive)
            return StatusCode(403, new { message = "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên." });

        var tokens = await _jwtService.GenerateTokensAsync(user);
        return Ok(tokens);
    }

    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDto dto)
    {
        var tokens = await _jwtService.RefreshAccessTokenAsync(dto.RefreshToken);
        return Ok(tokens);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequestDto dto)
    {
        await _jwtService.RevokeRefreshTokenAsync(dto.RefreshToken);
        return Ok(new { message = "Đăng xuất thành công." });
    }

    [HttpGet("profile")]
    [Authorize]
    public async Task<IActionResult> GetProfile()
    {
        var userId = GetCurrentUserId();
        var user = await _context.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException("Không tìm thấy tài khoản.");

        return Ok(new UserProfileDto(
            user.Id, user.FullName, user.Email, user.Role,
            user.AvatarUrl, user.Bio, user.InstructorRequestStatus, user.IsActive
        ));
    }

    [HttpPut("profile")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
    {
        var userId = GetCurrentUserId();
        var user = await _context.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException("Không tìm thấy tài khoản.");

        user.FullName = dto.FullName.Trim();
        if (!string.IsNullOrWhiteSpace(dto.AvatarUrl)) user.AvatarUrl = dto.AvatarUrl.Trim();
        if (dto.Bio != null) user.Bio = dto.Bio.Trim();

        await _context.SaveChangesAsync();

        return Ok(new UserProfileDto(
            user.Id, user.FullName, user.Email, user.Role,
            user.AvatarUrl, user.Bio, user.InstructorRequestStatus, user.IsActive
        ));
    }

    [HttpPut("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        var userId = GetCurrentUserId();
        var user = await _context.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException("Không tìm thấy tài khoản.");

        if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
            return BadRequest(new { message = "Mật khẩu hiện tại không đúng." });

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Đổi mật khẩu thành công." });
    }

    [HttpPost("request-instructor")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> RequestInstructor()
    {
        var userId = GetCurrentUserId();
        var user = await _context.Users.FindAsync(userId)
            ?? throw new KeyNotFoundException("Không tìm thấy tài khoản.");

        if (user.InstructorRequestStatus == "Pending")
            return BadRequest(new { message = "Yêu cầu đăng ký giảng viên của bạn đang chờ duyệt." });

        user.InstructorRequestStatus = "Pending";
        await _context.SaveChangesAsync();

        return Ok(new { message = "Đã gửi yêu cầu trở thành Giảng viên. Vui lòng chờ Quản trị viên phê duyệt." });
    }
}
