using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Perfume.Application.Abstractions;
using Perfume.Infrastructure.Identity;
using Perfume.Web.Features.Account.Models;
using Perfume.Web.Security;

namespace Perfume.Web.Features.Account;

public sealed class AccountController : Controller
{
    private const string GenericLoginError = "Invalid email or password.";

    private readonly UserManager<AppUser> _users;
    private readonly SignInManager<AppUser> _signIn;
    private readonly IEmailService _email;
    private readonly AbsoluteUrlBuilder _urls;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        UserManager<AppUser> users,
        SignInManager<AppUser> signIn,
        IEmailService email,
        AbsoluteUrlBuilder urls,
        ILogger<AccountController> logger)
    {
        _users = users;
        _signIn = signIn;
        _email = email;
        _urls = urls;
        _logger = logger;
    }

    private string RemoteIp => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    private static bool IsArabic => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";

    // ------------------------------------------------------------------ sign in

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
            return View(model);

        var user = await _users.FindByEmailAsync(model.Email);
        if (user is null)
        {
            // Spend the same time a real password check would take, so response timing
            // can't be used to discover which email addresses have accounts.
            _users.PasswordHasher.HashPassword(new AppUser(), model.Password);

            _logger.LogWarning("Sign-in failed for an unknown account from {RemoteIp}", RemoteIp);
            ModelState.AddModelError(string.Empty, GenericLoginError);
            return View(model);
        }

        // Removed email confirmation requirement for login.
        // if (!user.EmailConfirmed && await _users.CheckPasswordAsync(user, model.Password))
        //     return View("EmailNotConfirmed", new ResendConfirmationViewModel { Email = model.Email });

        var result = await _signIn.PasswordSignInAsync(
            user, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            _logger.LogInformation("User {UserId} signed in from {RemoteIp}", user.Id, RemoteIp);
            return RedirectToLocal(returnUrl);
        }

        if (result.IsLockedOut)
            _logger.LogWarning("User {UserId} is locked out after repeated failures (from {RemoteIp})", user.Id, RemoteIp);
        else
            _logger.LogWarning("Sign-in failed for user {UserId} from {RemoteIp}", user.Id, RemoteIp);

        ModelState.AddModelError(string.Empty,
            result.IsLockedOut
                ? "Account temporarily locked. Try again later."
                : GenericLoginError);

        return View(model);
    }

    // ------------------------------------------------------------------ registration + e-mail confirmation

    [HttpGet, AllowAnonymous]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost, AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = new AppUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName.Trim()
        };

        var result = await _users.CreateAsync(user, model.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                // Don't reveal whether an email is already registered.
                var message = error.Code is "DuplicateUserName" or "DuplicateEmail"
                    ? "Unable to register with these details."
                    : error.Description;

                ModelState.AddModelError(string.Empty, message);
            }
            return View(model);
        }

        _logger.LogInformation("New account {UserId} registered from {RemoteIp}", user.Id, RemoteIp);

        await SendConfirmationEmailAsync(user);
        return RedirectToAction(nameof(CheckEmail));
    }

    [HttpGet, AllowAnonymous]
    public IActionResult CheckEmail() => View();

    [HttpGet, AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> ConfirmEmail(string? userId, string? code)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(code))
            return View("ConfirmEmailResult", false);

        var user = await _users.FindByIdAsync(userId);
        if (user is null)
            return View("ConfirmEmailResult", false);

        if (!TryDecode(code, out var token))
            return View("ConfirmEmailResult", false);

        var result = await _users.ConfirmEmailAsync(user, token);

        if (result.Succeeded)
            _logger.LogInformation("User {UserId} confirmed their email", user.Id);

        return View("ConfirmEmailResult", result.Succeeded);
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ResendConfirmation() => View(new ResendConfirmationViewModel());

    [HttpPost, AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> ResendConfirmation(ResendConfirmationViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _users.FindByEmailAsync(model.Email);
        if (user is not null && !user.EmailConfirmed)
            await SendConfirmationEmailAsync(user);

        // Same answer whether or not the address exists.
        return RedirectToAction(nameof(CheckEmail));
    }

    // ------------------------------------------------------------------ forgot / reset password

    [HttpGet, AllowAnonymous]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost, AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _users.FindByEmailAsync(model.Email);
        if (user is not null)
        {
            var token = await _users.GeneratePasswordResetTokenAsync(user);
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var path = Url.Action(nameof(ResetPassword), "Account", new { userId = user.Id, code })!;

            var content = AccountEmails.ResetPassword(user.FullName, _urls.Build(path), IsArabic);
            await _email.SendAsync(user.Email!, content.Subject, content.Html, content.Text);

            _logger.LogInformation("Password reset requested for user {UserId} from {RemoteIp}", user.Id, RemoteIp);
        }
        else
        {
            _logger.LogWarning("Password reset requested for an unknown account from {RemoteIp}", RemoteIp);
        }

        // Always the same answer.
        return RedirectToAction(nameof(ForgotPasswordConfirmation));
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ForgotPasswordConfirmation() => View();

    [HttpGet, AllowAnonymous]
    public IActionResult ResetPassword(string? userId, string? code)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(code))
            return View("ResetPasswordInvalid");

        return View(new ResetPasswordViewModel { UserId = userId, Code = code });
    }

    [HttpPost, AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _users.FindByIdAsync(model.UserId);
        if (user is null || !TryDecode(model.Code, out var token))
            return View("ResetPasswordInvalid");

        var result = await _users.ResetPasswordAsync(user, token, model.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                var message = error.Code == "InvalidToken" ? null : error.Description;
                if (message is null)
                    return View("ResetPasswordInvalid");

                ModelState.AddModelError(string.Empty, message);
            }
            return View(model);
        }

        // Receiving the reset link proves the owner controls this mailbox.
        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            await _users.UpdateAsync(user);
        }

        _logger.LogInformation("User {UserId} reset their password from {RemoteIp}", user.Id, RemoteIp);
        return RedirectToAction(nameof(ResetPasswordConfirmation));
    }

    [HttpGet, AllowAnonymous]
    public IActionResult ResetPasswordConfirmation() => View();

    // ------------------------------------------------------------------ misc

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet, AllowAnonymous]
    public IActionResult AccessDenied() => View();

    private async Task SendConfirmationEmailAsync(AppUser user)
    {
        var token = await _users.GenerateEmailConfirmationTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var path = Url.Action(nameof(ConfirmEmail), "Account", new { userId = user.Id, code })!;

        var content = AccountEmails.Confirm(user.FullName, _urls.Build(path), IsArabic);
        await _email.SendAsync(user.Email!, content.Subject, content.Html, content.Text);
    }

    private static bool TryDecode(string code, out string token)
    {
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
            return true;
        }
        catch (FormatException)
        {
            token = string.Empty;
            return false;
        }
    }

    private IActionResult RedirectToLocal(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Home");
}
