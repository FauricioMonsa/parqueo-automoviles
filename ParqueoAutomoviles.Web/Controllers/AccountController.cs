using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParqueoAutomoviles.BusinessLogic.Contracts;

namespace ParqueoAutomoviles.Web.Controllers;

[AllowAnonymous]
public class AccountController(IPrqUsuarioRepository usuarioRepository) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null, string? error = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        ViewData["ErrorMessage"] = error;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ExternalLogin(string? returnUrl = null)
    {
        var properties = new AuthenticationProperties
        {
            RedirectUri = Url.Action(
                nameof(ExternalLoginCallback),
                "Account",
                new { returnUrl })
        };

        return Challenge(properties, GoogleDefaults.AuthenticationScheme);
    }

    [HttpGet]
    public async Task<IActionResult> ExternalLoginCallback(string? returnUrl = null, string? error = null)
    {
        if (!string.IsNullOrEmpty(error))
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login), new
            {
                returnUrl,
                error = "No fue posible iniciar sesión con Google."
            });
        }

        var authentication = await HttpContext.AuthenticateAsync(
            CookieAuthenticationDefaults.AuthenticationScheme);
        var externalPrincipal = authentication.Principal;
        if (!authentication.Succeeded || externalPrincipal is null)
        {
            return Login(returnUrl, "No fue posible validar la sesión de Google. Inténtelo de nuevo.");
        }

        var email = externalPrincipal.FindFirstValue(ClaimTypes.Email)
            ?? externalPrincipal.FindFirstValue("email");
        if (string.IsNullOrWhiteSpace(email))
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Login(returnUrl, "La cuenta de Google no proporcionó un correo electrónico.");
        }

        var name = externalPrincipal.FindFirstValue(ClaimTypes.Name)
            ?? externalPrincipal.FindFirstValue("name")
            ?? email;
        var user = await usuarioRepository.GetOrCreateAsync(email, name, "Google");
        var roles = await usuarioRepository.GetRoleNamesAsync(checked((int)user.Id));

        var claims = externalPrincipal.Claims.ToList();
        claims.RemoveAll(claim => claim.Type == ClaimTypes.Role);
        if (claims.All(claim => claim.Type != ClaimTypes.Name))
        {
            claims.Add(new Claim(ClaimTypes.Name, name));
        }
        if (claims.All(claim => claim.Type != ClaimTypes.Email))
        {
            claims.Add(new Claim(ClaimTypes.Email, email));
        }
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme,
            ClaimTypes.Name,
            ClaimTypes.Role);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();
}
