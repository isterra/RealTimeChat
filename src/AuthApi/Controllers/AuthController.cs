using AuthApi.AuthApi;
using AuthApi.Data;
using AuthApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace AuthApi.Controllers;

[ApiController]
[Route("[controller]")]
public class AuthController : ControllerBase
{
    private readonly AuthDbContext _dbContext;

    public AuthController(AuthDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // POST /auth/register
    [HttpPost("register")]
    public async Task<ActionResult> Register([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "Username and password are required." });
        }

        var usernameNormalized = request.Username.Trim().ToLowerInvariant();

        var exists = await _dbContext.Users
            .AnyAsync(u => u.Username.ToLower() == usernameNormalized);

        if (exists)
        {
            return Conflict(new { message = "Username already exists." });
        }

        var user = new User
        {
            Username = request.Username.Trim(),
            Password = request.Password,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync();

        return CreatedAtAction(nameof(Login), new { username = user.Username }, new
        {
            user.Id,
            user.Username
        });
    }

    // POST /auth/login
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        var usernameNormalized = request.Username.Trim().ToLowerInvariant();

        var user = await _dbContext.Users
            .FirstOrDefaultAsync(u =>
                u.Username.ToLower() == usernameNormalized &&
                u.Password == request.Password);

        if (user is null)
        {
            return Unauthorized(new { message = "Invalid username or password." });
        }

        var token = GenerateToken(user.Id.ToString(), user.Username);

        return Ok(new LoginResponse
        {
            Token = token,
            Username = user.Username,
            UserId = user.Id.ToString()
        });
    }

    [HttpGet("users/{username}")]
    public async Task<IActionResult> GetUserIdByUsername(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return BadRequest("Username is required.");

        var user = await _dbContext.Users
            .SingleOrDefaultAsync(u => u.Username == username);

        if (user == null)
            return NotFound();

        return Ok(new
        {
            userId = user.Id,
            username = user.Username
        });
    }

    private string GenerateToken(string userId, string username)
    {
        var keyBytes = Encoding.UTF8.GetBytes(JwtSettings.SecretKey);
        var securityKey = new SymmetricSecurityKey(keyBytes);
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("username", username)
        };

        var tokenDescriptor = new JwtSecurityToken(
            issuer: JwtSettings.Issuer,
            audience: JwtSettings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials
        );

        var handler = new JwtSecurityTokenHandler();
        return handler.WriteToken(tokenDescriptor);
    }
}
