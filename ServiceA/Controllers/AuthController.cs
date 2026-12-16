using Microsoft.AspNetCore.Mvc;
using ServiceA.Authentication;

namespace ServiceA.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly JwtTokenService _tokenService;
    private readonly IConfiguration _configuration;

    public AuthController(
        JwtTokenService tokenService,
        IConfiguration configuration)
    {
        _tokenService = tokenService;
        _configuration = configuration;
    }

    [HttpPost("login")]
    public IActionResult Login(LoginRequest request)
    {
        string? role = null;

        if (request.Username == _configuration["AUTH_ADMIN_USERNAME"] &&
            request.Password == _configuration["AUTH_ADMIN_PASSWORD"])
        {
            role = "Admin";
        }
        else if (request.Username == _configuration["AUTH_USER_USERNAME"] &&
                 request.Password == _configuration["AUTH_USER_PASSWORD"])
        {
            role = "User";
        }

        if (role == null)
            return Unauthorized("Invalid username or password.");

        var token = _tokenService.GenerateToken(request.Username, role);

        return Ok(new
        {
            accessToken = token,
            tokenType = "Bearer",
            role
        });
    }
}

public class LoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}