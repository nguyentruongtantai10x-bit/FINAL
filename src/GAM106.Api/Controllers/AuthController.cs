using GAM106.Api.Common;
using GAM106.Api.Dtos;
using GAM106.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GAM106.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly AuthService _service;

    public AuthController(AuthService service)
    {
        _service = service;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        => Ok(await _service.RegisterAsync(request));

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await _service.LoginAsync(request);
        Response.Cookies.Append(AuthCookie.Name, result.Token,
            BuildCookieOptions(DateTimeOffset.UtcNow.AddMinutes(AuthCookie.Minutes)));

        return Ok(new
        {
            message = "Đăng nhập thành công.",
            username = result.Username,
            displayName = result.DisplayName,
            role = result.Role
        });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
        => Ok(await _service.GetProfileAsync(UserContext.GetPlayerId(User)));

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var result = await _service.ChangePasswordAsync(UserContext.GetPlayerId(User), request);
        Response.Cookies.Append(AuthCookie.Name, "", BuildCookieOptions(DateTimeOffset.UnixEpoch));
        return Ok(result);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        var result = await _service.LogoutAsync(UserContext.GetPlayerId(User));
        Response.Cookies.Append(AuthCookie.Name, "", BuildCookieOptions(DateTimeOffset.UnixEpoch));
        return Ok(result);
    }

    private CookieOptions BuildCookieOptions(DateTimeOffset expires) => new()
    {
        HttpOnly = true,
        Secure = Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        Expires = expires,
        Path = "/"
    };
}
