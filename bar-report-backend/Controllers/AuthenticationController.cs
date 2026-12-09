using System.Security.Claims;
using bar_report_backend.Models;
using bar_report_backend.Services.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using LoginService = bar_report_backend.Services.Authentication.AuthenticationService;

namespace bar_report_backend.Controllers;

[Route("api/auth")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class AuthenticationController(LoginService authentication, IAntiforgery antiforgery) : ApiControllerBase
{
    [AllowAnonymous]
    [HttpGet("csrf")]
    public CsrfTokenResponse Csrf()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return new CsrfTokenResponse(AuthenticationSettings.CsrfHeader, tokens.RequestToken!);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [EnableRateLimiting(AuthenticationSettings.LoginLimiter)]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var principal = await authentication.Authenticate(request.Login, request.Password);
        if (principal is null)
            return Unauthorized(new ProblemDetails { Status = 401, Title = "Неверный логин или пароль." });
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { IsPersistent = false, AllowRefresh = false });
        HttpContext.User = principal;
        return new LoginResponse(Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!), Csrf());
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }
}
