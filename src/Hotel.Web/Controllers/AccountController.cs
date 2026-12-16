using System.Security.Claims;
using Hotel.Application.UseCases.Clients;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

public class AccountController(RegisterClient register, SignInClient signIn) : Controller
{
    [HttpGet] public IActionResult Register() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string? email, string? fullName, string? phone, string? password)
    {
        try
        {
            var c = await register.CallAsync(email ?? "", fullName ?? "", phone ?? "", password ?? "");
            await SignIn(c.Id, c.FullName);
            return RedirectToAction("Index", "Home");
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException)
        { ViewBag.Error = e.Message; return View(); }
    }

    [HttpGet] public IActionResult Login(string? returnUrl) { ViewBag.ReturnUrl = returnUrl; return View(); }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl)
    {
        var c = await signIn.CallAsync(email ?? "", password ?? "");
        if (c == null) { ViewBag.Error = "Wrong email or password."; ViewBag.ReturnUrl = returnUrl; return View(); }
        await SignIn(c.Id, c.FullName);
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl!) : RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    private Task SignIn(int id, string name) => HttpContext.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(new ClaimsIdentity(new[]
        { new Claim(ClaimTypes.NameIdentifier, id.ToString()), new Claim(ClaimTypes.Name, name) },
        CookieAuthenticationDefaults.AuthenticationScheme)));
}
