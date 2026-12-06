using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ELearning.API.Data;
using ELearning.API.Models.DTOs;
using ELearning.API.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace ELearning.API.Services;

public interface IJwtService
{
    Task<AuthResponseDto> GenerateTokensAsync(User user);
    Task<AuthResponseDto> RefreshAccessTokenAsync(string refreshToken);
    Task RevokeRefreshTokenAsync(string refreshToken);
}

public class JwtService : IJwtService
{
    private readonly IConfiguration _config;
    private readonly ApplicationDbContext _context;

    public JwtService(IConfiguration config, ApplicationDbContext context)
    {
        _config = config;
        _context = context;
    }

    public async Task<AuthResponseDto> GenerateTokensAsync(User user)
    {
        var secretKey = _config["Jwt:SecretKey"] ?? throw new InvalidOperationException("Thiếu cấu hình Jwt:SecretKey.");
        var issuer = _config["Jwt:Issuer"];
        var audience = _config["Jwt:Audience"];
        var accessMinutes = int.TryParse(_config["Jwt:AccessTokenExpirationMinutes"], out var m) ? m : 30;
        var refreshDays = int.TryParse(_config["Jwt:RefreshTokenExpirationDays"], out var d) ? d : 7;

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresAt = DateTime.UtcNow.AddMinutes(accessMinutes);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds
        );

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        var refreshTokenValue = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            Token = refreshTokenValue,
            ExpiresAt = DateTime.UtcNow.AddDays(refreshDays),
            IsRevoked = false
        };

        _context.RefreshTokens.Add(refreshTokenEntity);
        await _context.SaveChangesAsync();

        var profile = new UserProfileDto(
            user.Id, user.FullName, user.Email, user.Role,
            user.AvatarUrl, user.Bio, user.InstructorRequestStatus, user.IsActive
        );

        return new AuthResponseDto(accessToken, refreshTokenValue, expiresAt, profile);
    }

    public async Task<AuthResponseDto> RefreshAccessTokenAsync(string refreshToken)
    {
        var existingToken = await _context.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.Token == refreshToken);

        if (existingToken == null || existingToken.IsRevoked || existingToken.ExpiresAt <= DateTime.UtcNow)
            throw new InvalidOperationException("Refresh Token không hợp lệ hoặc đã hết hạn.");

        if (!existingToken.User.IsActive)
            throw new UnauthorizedAccessException("Tài khoản đã bị khóa.");

        // Token Rotation: thu hồi token cũ và cấp cặp token mới
        existingToken.IsRevoked = true;
        await _context.SaveChangesAsync();

        return await GenerateTokensAsync(existingToken.User);
    }

    public async Task RevokeRefreshTokenAsync(string refreshToken)
    {
        var existingToken = await _context.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.Token == refreshToken);

        if (existingToken != null && !existingToken.IsRevoked)
        {
            existingToken.IsRevoked = true;
            await _context.SaveChangesAsync();
        }
    }
}
