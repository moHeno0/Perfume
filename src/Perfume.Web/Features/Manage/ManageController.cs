using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Perfume.Infrastructure.Identity;
using Perfume.Web.Features.Manage.Models;

namespace Perfume.Web.Features.Manage;

[Route("manage")]
[Authorize]
public sealed class ManageController : Controller
{
    private readonly UserManager<AppUser> _users;
    private readonly SignInManager<AppUser> _signIn;
    private readonly ILogger<ManageController> _logger;

    public ManageController(
        UserManager<AppUser> users, SignInManager<AppUser> signIn, ILogger<ManageController> logger)
    {
        _users = users;
        _signIn = signIn;
        _logger = logger;
    }

    private static bool IsArabic => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        return View(new ManageIndexViewModel(user.FullName, user.Email ?? string.Empty, user.EmailConfirmed));
    }

    [HttpGet("password")]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost("password")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var result = await _users.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty,
                    error.Code == "PasswordMismatch" ? "The current password is incorrect." : error.Description);
            }

            _logger.LogWarning("Password change failed for user {UserId}", user.Id);
            return View(model);
        }

        // Keeps this session signed in; other sessions end within a few minutes.
        await _signIn.RefreshSignInAsync(user);

        _logger.LogInformation("User {UserId} changed their password", user.Id);
        TempData["ManageMessage"] = IsArabic ? "تم تغيير كلمة المرور." : "Your password was changed.";
        return RedirectToAction(nameof(Index));
    }
}
