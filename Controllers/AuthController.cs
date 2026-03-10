using BCrypt.Net; // 确保已安装 BCrypt.Net-Next NuGet 包
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using 叶宝阳2.DBContext;
using 叶宝阳2.Models;


namespace PermissionDemo.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly SqlServerDBContext _context;
    private readonly IConfiguration _config;

    public AuthController(SqlServerDBContext context, IConfiguration config)
    {
        _context = context;
        _config = config;

        // 调试：输出所有配置键（仅在开发环境使用）
        foreach (var kvp in _config.AsEnumerable())
        {
            Console.WriteLine($"{kvp.Key} = {kvp.Value}");
        }
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        if (await _context.Users.AnyAsync(u => u.UserName == dto.UserName))
            return BadRequest("用户名已存在");

        var user = new User
        {
            UserName = dto.UserName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Email = dto.Email
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return Ok("注册成功");
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var user = await _context.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(u => u.UserName == dto.UserName);

        // 修复 CS0234: 使用 BCrypt.Net.BCrypt.Verify
        // 修复 CS1061: 确保 User 类型有 PasswordHash 属性（已在签名中确认）
        if (user == null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            return Unauthorized("用户名或密码错误");

        // 生成访问令牌
        var accessToken = GenerateJwtToken(user);

        // 生成刷新令牌
        var refreshToken = GenerateRefreshToken();
        var refreshTokenEntity = new RefreshToken
        {
            Token = refreshToken,
            UserId = user.Id,
            ExpiryDate = DateTime.UtcNow.AddDays(7),
            DeviceInfo = HttpContext.Request.Headers["User-Agent"].ToString()
        };
        _context.RefreshTokens.Add(refreshTokenEntity);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            accessToken,
            refreshToken,
            expiresIn = 7200 // 2小时（秒）
        });
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(TokenRefreshDto dto)
    {
        var refreshToken = await _context.RefreshTokens
            .Include(rt => rt.User)
                .ThenInclude(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                        .ThenInclude(r => r.RolePermissions)
                            .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(rt => rt.Token == dto.RefreshToken);

        if (refreshToken == null || refreshToken.IsRevoked || refreshToken.ExpiryDate < DateTime.UtcNow)
            return Unauthorized("无效的刷新令牌");

        // 生成新的访问令牌
        var newAccessToken = GenerateJwtToken(refreshToken.User);

        // 生成新的刷新令牌（可选：轮换刷新令牌）
        var newRefreshToken = GenerateRefreshToken();
        refreshToken.IsRevoked = true; // 撤销旧令牌
        _context.RefreshTokens.Add(new RefreshToken
        {
            Token = newRefreshToken,
            UserId = refreshToken.UserId,
            ExpiryDate = DateTime.UtcNow.AddDays(7),
            DeviceInfo = refreshToken.DeviceInfo
        });
        await _context.SaveChangesAsync();

        return Ok(new
        {
            accessToken = newAccessToken,
            refreshToken = newRefreshToken,
            expiresIn = 7200
        });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var refreshTokens = await _context.RefreshTokens
            .Where(rt => rt.UserId == userId && !rt.IsRevoked)
            .ToListAsync();
        foreach (var rt in refreshTokens)
        {
            rt.IsRevoked = true;
        }
        await _context.SaveChangesAsync();
        return Ok();
    }

    private string GenerateJwtToken(User user)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, user.UserName),
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())
        };

        // 添加角色和权限到 Claims
        foreach (var userRole in user.UserRoles)
        {
            claims.Add(new Claim(ClaimTypes.Role, userRole.Role.Name));
            foreach (var perm in userRole.Role.RolePermissions)
            {
                claims.Add(new Claim("Permission", perm.Permission.Name));
            }
        }
      

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["JwtSettings:SecretKey"]));
        var expires = DateTime.Now.AddMinutes(Convert.ToDouble(_config["JwtSettings:ExpireMinutes"]));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
 

        var token = new JwtSecurityToken(
            issuer: _config["JwtSettings:Issuer"],
            audience: _config["JwtSettings:Audience"],
            claims: claims,
            expires: expires,
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private string GenerateRefreshToken()
    {
        var randomNumber = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }
}

// DTO 类
public class RegisterDto
{
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class LoginDto
{
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class TokenRefreshDto
{
    public string AccessToken { get; set; } = string.Empty; // 可选，用于黑名单
    public string RefreshToken { get; set; } = string.Empty;
}