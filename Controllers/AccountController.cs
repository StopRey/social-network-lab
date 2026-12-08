using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SocialNetwork.Infrastructure;
using SocialNetwork.Models;
using SocialNetwork.Models.Account;
using SocialNetwork.Services;

namespace SocialNetwork.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly PeopleService _people;

    public AccountController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager,
        PeopleService people)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _people = people;
    }

    [AllowAnonymous]
    public IActionResult Register()
    {
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        model.Email = model.Email.Trim();

        if (ModelState.IsValid && await _people.EmailTakenAsync(model.Email))
        {
            ModelState.AddModelError(nameof(model.Email), "A user with this email already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // One person = account (email + password) + profile (shown in the list of users).
        var profile = new User
        {
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            Email = model.Email,
            BirthDate = model.BirthDate!.Value.Date,
            City = model.City.Trim()
        };

        var errors = await _people.CreateAsync(profile, model.Password, Roles.User);
        if (errors.Count > 0)
        {
            foreach (var error in errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return View(model);
        }

        var account = await _userManager.FindByEmailAsync(model.Email);
        await _signInManager.SignInAsync(account!, isPersistent: false);

        TempData["Success"] = $"Welcome, {profile.FullName}! Your account and profile have been created.";
        return RedirectToAction("Details", "Users", new { id = profile.Id });
    }

    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            TempData["Success"] = "You are signed in.";
            return Url.IsLocalUrl(model.ReturnUrl)
                ? Redirect(model.ReturnUrl)
                : RedirectToAction("Index", "Home");
        }

        ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? "This account is locked. Try again later or contact an administrator."
            : "Wrong email or password.");
        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        TempData["Success"] = "You are signed out.";
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
