using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace LojaDigital.Controllers;

/// <summary>Páginas de login e cadastro. A autenticação em si é feita pela API (/api/auth).</summary>
public class AccountController : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        var safeUrl = SafeUrl(returnUrl);
        if (User.Identity?.IsAuthenticated == true)
            return LocalRedirect(safeUrl);

        ViewBag.ReturnUrl = safeUrl;
        return View();
    }

    [HttpGet]
    public IActionResult Register(string? returnUrl = null)
    {
        var safeUrl = SafeUrl(returnUrl);
        if (User.Identity?.IsAuthenticated == true)
            return LocalRedirect(safeUrl);

        ViewBag.ReturnUrl = safeUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    // Só aceita endereços locais, evitando redirecionamento para sites externos (open redirect).
    private string SafeUrl(string? url)
        => !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? url : "/";
}
