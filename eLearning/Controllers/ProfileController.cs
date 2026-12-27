using eLearning.Models;
using eLearning.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace eLearning.Controllers;

public class ProfileController(UserManager<User> users, SignInManager<User> sessions) : PlatformController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var member = await users.GetUserAsync(User);
        if (member == null) return NotFound();
        return View(new ProfileViewModel
        {
            HasPassword = await users.HasPasswordAsync(member),
            FirstName = member.FirstName, LastName = member.LastName,
            Bio = member.Bio, PhoneNumber = member.PhoneNumber
        });
    }

    [HttpPost]
    public async Task<IActionResult> Index(ProfileViewModel input)
    {
        var member = await users.GetUserAsync(User);
        if (member == null) return NotFound();
        input.HasPassword = await users.HasPasswordAsync(member);
        if (!ModelState.IsValid) return View(input);
        member.FirstName = input.FirstName.Trim();
        member.LastName = input.LastName.Trim();
        member.Bio = input.Bio?.Trim();
        if (member.PhoneNumber != input.PhoneNumber) member.PhoneNumberConfirmed = false;
        member.PhoneNumber = input.PhoneNumber;
        var result = await users.UpdateAsync(member);
        if (result.Succeeded) return Notice("Profile saved.", nameof(Index));
        foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
        return View(input);
    }

    [HttpGet]
    public IActionResult Password() => View();

    [HttpPost]
    public async Task<IActionResult> Password(ChangePasswordViewModel input)
    {
        if (!ModelState.IsValid) return View(input);
        var member = await users.GetUserAsync(User);
        if (member == null) return NotFound();
        var result = await users.ChangePasswordAsync(member, input.CurrentPassword, input.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
            return View(input);
        }
        await sessions.RefreshSignInAsync(member);
        return Notice("Password changed.", nameof(Index));
    }
}
