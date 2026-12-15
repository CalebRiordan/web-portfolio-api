using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using PanChatApi.Models;
using Serilog;

namespace WebPortfolioApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IConfiguration config) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] UserDto request)
    {
        var expectedUser = config["Admin:Username"];
        var expectedHash = config["Admin:PasswordHash"];

        Log.Information("### User ###");
        Log.Information($"Expected: {expectedUser}");
        Log.Information($"Received: {request.Username}");

        Log.Information("### Password ###");
        Log.Information($"Expected: {expectedHash}");
        Log.Information($"Received: {BCrypt.Net.BCrypt.HashPassword(request.Password)}");

        Log.Information((expectedHash == null).ToString());
        Log.Information((!string.Equals(request.Username, expectedUser)).ToString());
        Log.Information((!BCrypt.Net.BCrypt.Verify(request.Password, expectedHash)).ToString());

        if (
            expectedHash == null
            || !string.Equals(request.Username, expectedUser)
            || !BCrypt.Net.BCrypt.Verify(request.Password, expectedHash)
        )
            return Unauthorized("Invalid credentials");

        return Ok(new { token = CreateToken(request) });
    }

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me()
    {
        return Ok(
            new
            {
                isAuthenticated = true,
                userId = User.FindFirstValue(ClaimTypes.NameIdentifier),
                name = User.Identity?.Name,
            }
        );
    }

    private string CreateToken(UserDto user)
    {
        var jwtKey =
            config["Jwt:Key"] ?? throw new InvalidOperationException("JWT Key not configured");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new JwtSecurityToken(
            claims: [new(ClaimTypes.Name, user.Username)],
            expires: DateTime.Now.AddDays(30),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
    }
}
