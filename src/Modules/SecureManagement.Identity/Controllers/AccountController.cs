using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SecureManagement.Identity.Persistence;

namespace SecureManagement.Identity.Controllers;

[Route("account"), AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AccountController(SignInManager<Staff> login, UserManager<Staff> users) : Controller
{
    private string ReturnPath(string? path) => Url.IsLocalUrl(path) ? path! : "/account/enroll";

    [HttpGet("login")]
    public IActionResult Login(string? returnUrl) => View(model: ReturnPath(returnUrl));

    [HttpPost("login"), EnableRateLimiting("login")]
    public async Task<IActionResult> Login(string username, string password, string? returnUrl)
    {
        var path = ReturnPath(returnUrl);
        if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
        {
            var result = await login.PasswordSignInAsync(username, password, false, lockoutOnFailure: true);
            if (result.RequiresTwoFactor) return RedirectToAction(nameof(Verify), new { returnUrl = path });
            if (result.Succeeded) return LocalRedirect(path);
        }
        ModelState.AddModelError("", "Unable to sign in. Check your details or try again later.");
        return View(model: path);
    }

    [HttpGet("verify")]
    public IActionResult Verify(string? returnUrl) => View(model: ReturnPath(returnUrl));

    [HttpPost("verify"), EnableRateLimiting("login")]
    public async Task<IActionResult> Verify(string code, string? returnUrl)
    {
        var path = ReturnPath(returnUrl);
        var result = await login.TwoFactorAuthenticatorSignInAsync(code?.Trim() ?? "", false, false);
        if (result.Succeeded) return LocalRedirect(path);
        ModelState.AddModelError("", "Unable to verify that code.");
        return View(model: path);
    }

    [Authorize, HttpGet("enroll")]
    public async Task<IActionResult> Enroll()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        return View(model: await users.GetTwoFactorEnabledAsync(user) ? "enabled" : "");
    }

    [Authorize, HttpPost("enroll"), EnableRateLimiting("login")]
    public async Task<IActionResult> Enroll(string? password, string? code)
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        if (await users.GetTwoFactorEnabledAsync(user)) return View(model: "enabled");
        if (!(await login.CheckPasswordSignInAsync(user, password ?? "", true)).Succeeded)
        {
            ModelState.AddModelError("", "Verify your password to continue.");
            return View(model: "");
        }
        if (await users.GetAuthenticatorKeyAsync(user) is null &&
            !(await users.ResetAuthenticatorKeyAsync(user)).Succeeded) return StatusCode(500);
        if (code is not null)
        {
            if (await users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, code.Trim())
                && (await users.SetTwoFactorEnabledAsync(user, true)).Succeeded)
            {
                await login.RefreshSignInAsync(user);
                return View(model: "enabled");
            }
            ModelState.AddModelError("", "Check the code and try again.");
        }
        return View(model: await users.GetAuthenticatorKeyAsync(user));
    }
}
