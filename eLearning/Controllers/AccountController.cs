using System.Security.Claims;
using System.Net;
using System.Net.Mail;
using eLearning.Models;
using eLearning.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace eLearning.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AccountController(UserManager<User> users, SignInManager<User> sessions,
    IConfiguration config, ILogger<AccountController> logger) : Controller
{
    [HttpGet]
    public IActionResult SignUp(int? courseId)
    {
        ViewData["CourseId"] = courseId;
        return View();
    }

    private IActionResult AfterLogin(int? courseId) =>
        Url.IsLocalUrl(Request.Query["returnUrl"]) ? LocalRedirect(Request.Query["returnUrl"].ToString())
        : courseId.HasValue
        ? RedirectToAction("Details", "Courses", new { id = courseId.Value })
        : RedirectToAction("Index", "Learning");

    [HttpPost, Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("account")]
    public async Task<IActionResult> SignUp(SignUpModel model, int? courseId)
    {
        ViewData["CourseId"] = courseId;
        if (!ModelState.IsValid) return View(model);

        var user = new User
        {
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            Email = model.Email.Trim(),
            UserName = model.Email.Trim()
        };
        var result = await users.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);
            return View(model);
        }

        if (!(await users.AddToRoleAsync(user, "Student")).Succeeded)
        {
            await users.DeleteAsync(user);
            ModelState.AddModelError("", "Registration could not be completed. Please try again.");
            return View(model);
        }
        await sessions.SignInAsync(user, false);
        return AfterLogin(courseId);
    }

    [HttpGet]
    public IActionResult SignIn(int? courseId)
    {
        ViewData["CourseId"] = courseId;
        return View();
    }

    [HttpPost, Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("account")]
    public async Task<IActionResult> Google(int? courseId)
    {
        if (!(await sessions.GetExternalAuthenticationSchemesAsync()).Any(s => s.Name == "Google"))
            return NotFound();

        var properties = sessions.ConfigureExternalAuthenticationProperties("Google", Url.Action(nameof(GoogleCallback), new { courseId, returnUrl = Request.Query["returnUrl"].ToString() }));
        return Challenge(properties, "Google");
    }

    [HttpGet]
    public async Task<IActionResult> GoogleCallback(int? courseId)
    {
        var info = await sessions.GetExternalLoginInfoAsync();
        if (info == null) return RedirectToAction(nameof(SignIn));

        var login = await sessions.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, false);
        if (login.Succeeded) return AfterLogin(courseId);

        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (!login.IsLockedOut && email != null && await users.FindByEmailAsync(email) == null)
        {
            var user = new User
            {
                Email = email,
                UserName = email,
                FirstName = info.Principal.FindFirstValue(ClaimTypes.GivenName) ?? "",
                LastName = info.Principal.FindFirstValue(ClaimTypes.Surname) ?? ""
            };
            if ((await users.CreateAsync(user)).Succeeded)
            {
                if ((await users.AddLoginAsync(user, info)).Succeeded
                    && (await users.AddToRoleAsync(user, "Student")).Succeeded)
                {
                    await sessions.SignInAsync(user, false);
                    return AfterLogin(courseId);
                }
                await users.DeleteAsync(user);
            }
        }

        TempData["Message"] = "Google sign-in failed. If you already have an account, use your original sign-in method.";
        return RedirectToAction(nameof(SignIn));
    }

    [HttpPost, Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("account")]
    public async Task<IActionResult> SignIn(SignInModel model, int? courseId)
    {
        ViewData["CourseId"] = courseId;
        if (!ModelState.IsValid) return View(model);

        var result = await sessions.PasswordSignInAsync(model.Email.Trim(), model.Password,
            isPersistent: false, lockoutOnFailure: true);
        if (result.Succeeded) return AfterLogin(courseId);

        ModelState.AddModelError("", "Unable to sign in. Check your email and password or try again later.");
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> LogOut()
    {
        await sessions.SignOutAsync();
        return RedirectToAction(nameof(SignIn));
    }

    [HttpGet]
    public IActionResult ForgotPassword() => View();

    [HttpPost, Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("account")]
    public async Task<IActionResult> ForgotPassword(EmailModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var smtp = config.GetSection("Smtp");
        if (string.IsNullOrWhiteSpace(smtp["Host"]) || string.IsNullOrWhiteSpace(smtp["From"])
            || !Uri.TryCreate(config["PublicUrl"], UriKind.Absolute, out var origin)
            || origin.Scheme != Uri.UriSchemeHttps)
        {
            ModelState.AddModelError("", "Password reset emails are currently unavailable.");
            return View(model);
        }

        var user = await users.FindByEmailAsync(model.Email.Trim());
        if (user != null)
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            var link = Url.Action(nameof(ResetPassword), "Account", new { user.Email, token },
                origin.Scheme, origin.Authority);
            try
            {
                using var client = new SmtpClient(smtp["Host"], smtp.GetValue("Port", 587))
                {
                    EnableSsl = true,
                    Credentials = new NetworkCredential(smtp["Username"], smtp["Password"])
                };
                await client.SendMailAsync(smtp["From"]!, user.Email!, "Reset your eLearning password",
                    $"Choose a new password here: {link}\nIf you didn't request this, ignore this email.");
            }
            catch (SmtpException error)
            {
                logger.LogError("Password reset delivery failed with status {Status}", error.StatusCode);
            }
        }

        TempData["Message"] = "If your account exists, check your inbox for a reset link.";
        return RedirectToAction(nameof(ForgotPassword));
    }

    [HttpGet]
    public IActionResult ResetPassword(string email, string token)
    {
        if (!ModelState.IsValid) return RedirectToAction(nameof(ForgotPassword));
        return View(new ResetPasswordModel { Email = email, Token = token });
    }

    [HttpPost, Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("account")]
    public async Task<IActionResult> ResetPassword(ResetPasswordModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await users.FindByEmailAsync(model.Email);
        if (user != null)
        {
            var result = await users.ResetPasswordAsync(user, model.Token, model.Password);
            if (result.Succeeded)
            {
                TempData["Message"] = "Password updated. Sign in with your new password.";
                return RedirectToAction(nameof(SignIn));
            }
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);
        }
        else
        {
            ModelState.AddModelError("", "Invalid reset link.");
        }
        return View(model);
    }
}
