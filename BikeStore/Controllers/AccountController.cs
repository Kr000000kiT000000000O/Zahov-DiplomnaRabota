using BikeStore.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BikeStore.Controllers;

[Route("Identity/Account/[action]")]
[AutoValidateAntiforgeryToken]
public sealed class AccountController(UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn) : Controller
{
    [HttpGet]
    public IActionResult Register(string? returnUrl) => Form(true, returnUrl);

    [HttpGet]
    public IActionResult Login(string? returnUrl) => Form(false, returnUrl);

    private IActionResult Form(bool register, string? returnUrl)
    {
        ViewData["Register"] = register;
        ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl) ? returnUrl : "/";
        return View("Account");
    }

    private IActionResult ContinueTo(string? url) => LocalRedirect(Url.IsLocalUrl(url) ? url! : "/");

    [HttpPost]
    public async Task<IActionResult> Register([Bind(Prefix="Input")] Credentials input, string? returnUrl)
    {
        if (input.Password != input.ConfirmPassword)
            ModelState.AddModelError("", "Паролите не съвпадат.");
        if (!ModelState.IsValid) return Form(true, returnUrl);
        var user = new ApplicationUser { UserName = input.Email, Email = input.Email };
        var result = await users.CreateAsync(user, input.Password!);
        if (!result.Succeeded)
        {
            foreach (var message in result.Errors.Select(e => e.Code switch
            {
                "DuplicateUserName" or "DuplicateEmail" => "Този имейл вече е регистриран.",
                "InvalidEmail" or "InvalidUserName" => "Провери имейл адреса.",
                _ => "Избери парола, която отговаря на всички изброени условия."
            }).Distinct()) ModelState.AddModelError("", message);
            return Form(true, returnUrl);
        }
        await signIn.SignInAsync(user, false);
        return ContinueTo(returnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Login([Bind(Prefix="Input")] Credentials input, string? returnUrl)
    {
        if (!ModelState.IsValid) return Form(false, returnUrl);
        var result = await signIn.PasswordSignInAsync(input.Email!, input.Password!, input.RememberMe, true);
        if (result.Succeeded) return ContinueTo(returnUrl);
        ModelState.AddModelError("", result.IsLockedOut ? "Опитай отново след няколко минути." : "Грешен имейл или парола.");
        return Form(false, returnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        HttpContext.Session.Clear();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = 403;
        return View();
    }
}
