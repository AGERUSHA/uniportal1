using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using UniPortal.Domain;
using UniPortal.ViewModels;

namespace UniPortal.Controllers;

/// <summary>Тіркелу, кіру, шығу. UserManager — пайдаланушы мен рөлдер, SignInManager — cookie арқылы кіру/шығу.</summary>
[Route("auth")]
public class AuthController : Controller
{
    private readonly UserManager<AppUser> _users;
    private readonly SignInManager<AppUser> _signIn;
    private readonly ILogger<AuthController> _log;

    public AuthController(UserManager<AppUser> users, SignInManager<AppUser> signIn, ILogger<AuthController> log)
    {
        _users = users;
        _signIn = signIn;
        _log = log;
    }

    [HttpGet("register"), AllowAnonymous]
    public IActionResult Register() => View(new RegisterInput());

    [HttpPost("register"), AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterInput input)
    {
        if (!ModelState.IsValid) return View(input);

        var user = new AppUser { UserName = input.Email, Email = input.Email, FullName = input.FullName.Trim() };
        var created = await _users.CreateAsync(user, input.Password);
        if (!created.Succeeded)
        {
            foreach (var e in created.Errors) ModelState.AddModelError(string.Empty, e.Description);
            _log.LogWarning("Тіркелу сәтсіз {Email}: {Codes}", input.Email, string.Join(",", created.Errors.Select(e => e.Code)));
            return View(input);
        }

        // Рөлді формадан алмаймыз: әр жаңа пайдаланушы — Student.
        var role = await _users.AddToRoleAsync(user, Roles.Student);
        if (!role.Succeeded)
        {
            await _users.DeleteAsync(user); // рөлсіз пайдаланушы қалмасын
            _log.LogError("Student рөлі берілмеді, пайдаланушы өшірілді: {Email}", input.Email);
            ModelState.AddModelError(string.Empty, "Тіркелу аяқталмады, қайталап көріңіз.");
            return View(input);
        }

        await _signIn.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Index", "Students");
    }

    [HttpGet("signin"), AllowAnonymous]
    public IActionResult Login(string? returnUrl) => View(new SignInInput { ReturnUrl = returnUrl });

    [HttpPost("signin"), AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(SignInInput input)
    {
        if (!ModelState.IsValid) return View(input);

        var result = await _signIn.PasswordSignInAsync(input.Email, input.Password, input.Remember, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            return Url.IsLocalUrl(input.ReturnUrl) ? LocalRedirect(input.ReturnUrl!) : RedirectToAction("Index", "Students");
        }

        ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? "Қате әрекет тым көп болды. Аккаунт уақытша бұғатталды."
            : "Email немесе құпиясөз дұрыс емес.");
        _log.LogWarning("Кіру сәтсіз: {Email}, бұғатталды: {Locked}", input.Email, result.IsLockedOut);
        return View(input);
    }

    // Шығу тек POST арқылы (сілтеме арқылы біреуді жүйеден шығарып жіберу мүмкін болмауы үшін)
    [HttpPost("signout"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet("denied")]
    public IActionResult Denied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }
}
