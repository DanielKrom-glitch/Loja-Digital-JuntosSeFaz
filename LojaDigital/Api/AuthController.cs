using System.Security.Claims;
using LojaDigital.Dtos;
using LojaDigital.Infrastructure;
using LojaDigital.Models;
using LojaDigital.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LojaDigital.Api;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService auth) : ControllerBase
{
    /// <summary>Cria uma conta e já inicia a sessão.</summary>
    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        var user = await auth.RegisterAsync(request, ct);
        await SignInAsync(user);
        return Ok(UserResponse.From(user));
    }

    /// <summary>Inicia a sessão (cookie HttpOnly).</summary>
    [HttpPost("login")]
    public async Task<ActionResult<UserResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var user = await auth.ValidateAsync(request.Email, request.Password, ct);

        if (user is null)
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Credenciais inválidas",
                Detail = "E-mail ou senha incorretos."
            });

        await SignInAsync(user);
        return Ok(UserResponse.From(user));
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    /// <summary>Dados do usuário logado.</summary>
    [Authorize]
    [HttpGet("me")]
    public ActionResult<UserResponse> Me()
    {
        var buyer = User.ToBuyer();
        return Ok(new UserResponse(buyer.UserId, buyer.Name, buyer.Email));
    }

    private Task SignInAsync(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Email, user.Email)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }
}
