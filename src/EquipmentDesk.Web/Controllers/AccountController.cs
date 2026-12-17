using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EquipmentDesk.Web.Models;

namespace EquipmentDesk.Web.Controllers;

/// <summary>
/// Signing in, registering and signing out. ASP.NET Core Identity does the
/// careful parts: it stores passwords as slow hashes, counts wrong tries and
/// locks a sign-in after too many. This controller decides what the pages say.
/// </summary>
[AllowAnonymous]
public class AccountController : Controller
{
    public const int NameMin = 3;
    public const int NameMax = 30;
    public const int PasswordMin = 10;

    private const string WrongNameOrPassword = "That name and password do not match.";

    // Used when someone signs in with a name that has no sign-in. See Login.
    private static readonly IdentityUser Nobody = new("nobody");
    private static string? _nobodysHash;

    private readonly UserManager<IdentityUser> _users;
    private readonly SignInManager<IdentityUser> _signIn;
    private readonly IConfiguration _settings;

    public AccountController(UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn, IConfiguration settings)
    {
        _users = users;
        _signIn = signIn;
        _settings = settings;
    }

    // /Account/Login, where anyone not signed in is sent first.
    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return GoTo(returnUrl);
        }

        ViewData["CanRegister"] = await RegistrationIsOpenAsync();
        return View(new LoginForm { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginForm form)
    {
        var name = form.Name?.Trim() ?? "";
        var password = form.Password ?? "";
        string problem;

        if (name.Length == 0 || password.Length == 0)
        {
            problem = "Enter your name and your password.";
        }
        else
        {
            var user = await _users.FindByNameAsync(name);
            if (user is null)
            {
                // Check the password against a made-up one anyway, so the answer
                // takes about as long as it does for a real name, and the time
                // taken does not give away which names have a sign-in.
                _nobodysHash ??= _users.PasswordHasher.HashPassword(Nobody, Guid.NewGuid().ToString());
                _users.PasswordHasher.VerifyHashedPassword(Nobody, _nobodysHash, password);
                problem = WrongNameOrPassword;
            }
            else
            {
                var result = await _signIn.PasswordSignInAsync(user, password, form.Remember, lockoutOnFailure: true);
                if (result.Succeeded)
                {
                    return GoTo(form.ReturnUrl);
                }

                // The same words whether the name or the password was wrong.
                problem = result.IsLockedOut
                    ? "Too many wrong tries for that name. Wait 15 minutes, then try again."
                    : WrongNameOrPassword;
            }
        }

        ViewData["Problem"] = problem;
        ViewData["CanRegister"] = await RegistrationIsOpenAsync();
        form.Password = null;
        return View(form);
    }

    // /Account/Register
    [HttpGet]
    public async Task<IActionResult> Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction(nameof(HomeController.Index), "Home");
        }

        if (!await RegistrationIsOpenAsync())
        {
            return View("Closed");
        }

        return View(new RegisterForm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterForm form)
    {
        if (!await RegistrationIsOpenAsync())
        {
            return View("Closed");
        }

        var name = form.Name?.Trim() ?? "";
        var password = form.Password ?? "";
        var problems = new List<(string Field, string Message)>();

        if (name.Length < NameMin || name.Length > NameMax)
        {
            problems.Add((nameof(RegisterForm.Name), $"Choose a name of {NameMin} to {NameMax} characters."));
        }

        if (password.Length < PasswordMin)
        {
            problems.Add((nameof(RegisterForm.Password), $"Use at least {PasswordMin} characters."));
        }
        else if (string.Equals(password, name, StringComparison.OrdinalIgnoreCase))
        {
            problems.Add((nameof(RegisterForm.Password), "Choose a password that is different from your name."));
        }
        else if (password != form.Again)
        {
            problems.Add((nameof(RegisterForm.Again), "The two passwords are not the same."));
        }

        if (problems.Count == 0)
        {
            var user = new IdentityUser(name);
            var created = await _users.CreateAsync(user, password);
            if (created.Succeeded)
            {
                await _signIn.SignInAsync(user, isPersistent: false);
                TempData["Notice"] = "You are registered and signed in.";
                return RedirectToAction(nameof(HomeController.Index), "Home");
            }

            problems.AddRange(created.Errors.Select(Explain));
        }

        foreach (var (field, message) in problems)
        {
            ModelState.AddModelError(field, message);
        }

        form.Password = null;
        form.Again = null;
        return View(form);
    }

    // POST only: a link could be followed by a page on another site, and sign
    // someone out without them asking. A form carries the anti-forgery token.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        TempData["Notice"] = "You are signed out.";
        return RedirectToAction(nameof(Login));
    }

    // Registration is open unless the settings close it. The very first sign-in
    // can always be made, so a new copy of the app is never locked to everyone.
    private async Task<bool> RegistrationIsOpenAsync()
    {
        return _settings.GetValue("SignIn:AllowRegistration", true) || !await _users.Users.AnyAsync();
    }

    // Only ever back to a page of this app, never to an address someone put in the link.
    private IActionResult GoTo(string? returnUrl)
    {
        return Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl!)
            : RedirectToAction(nameof(HomeController.Index), "Home");
    }

    // Identity's problems, in the words this app uses, beside the field they belong to.
    private static (string Field, string Message) Explain(IdentityError error) => error.Code switch
    {
        "DuplicateUserName" => (nameof(RegisterForm.Name), "That name is taken. Choose another."),
        "InvalidUserName" => (nameof(RegisterForm.Name), "Use only letters, numbers and these marks: - . _ @ +"),
        "PasswordTooShort" => (nameof(RegisterForm.Password), $"Use at least {PasswordMin} characters."),
        _ when error.Code.StartsWith("Password", StringComparison.Ordinal) => (nameof(RegisterForm.Password), error.Description),
        _ => (nameof(RegisterForm.Name), error.Description),
    };
}
