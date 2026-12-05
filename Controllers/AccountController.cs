// AccountController — тіркелу, кіру, шығу және AccessDenied беттері.
// Барлық POST әрекеттерінде [ValidateAntiForgeryToken] бар: бұл CSRF шабуылынан қорғайды
// (форма тек біздің сайттан жіберілгенін тексереді).
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using StudentIdentityApp.Models;
using StudentIdentityApp.ViewModels;

namespace StudentIdentityApp.Controllers;

public class AccountController : Controller
{
    // UserManager — пайдаланушыны құру, іздеу, рөлге қосу (AspNetUsers / AspNetUserRoles кестелері).
    private readonly UserManager<ApplicationUser> _userManager;

    // SignInManager — құпиясөзді тексеріп, кіру cookie-ін беру және шығу (cookie-ді өшіру).
    private readonly SignInManager<ApplicationUser> _signInManager;

    private readonly ILogger<AccountController> _logger;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _logger = logger;
    }

    // ---------- Тіркелу ----------

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        // Атрибуттар бойынша тексеру ([Required], [EmailAddress], [Compare] т.б.)
        if (!ModelState.IsValid)
            return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FirstName = model.FirstName,
            LastName = model.LastName
        };

        // CreateAsync құпиясөзді талаптар бойынша тексереді, хэштейді және AspNetUsers-ке жазады.
        var result = await _userManager.CreateAsync(user, model.Password);

        if (result.Succeeded)
        {
            // Рөл формадан келмейді — жаңа пайдаланушыға тек сервер "Student" рөлін береді.
            var roleResult = await _userManager.AddToRoleAsync(user, "Student");

            // Рөл берілмесе, пайдаланушы рөлсіз қалмауы үшін оны өшіреміз (rollback).
            if (!roleResult.Succeeded)
            {
                foreach (var error in roleResult.Errors)
                {
                    _logger.LogError("Student рөлі берілмеді ({Email}): {Code} — {Description}",
                        model.Email, error.Code, error.Description);
                }

                await _userManager.DeleteAsync(user);
                ModelState.AddModelError(string.Empty, "Тіркелу кезінде қате шықты. Қайталап көріңіз.");
                return View(model);
            }

            _logger.LogInformation("Жаңа пайдаланушы тіркелді: {Email}", model.Email);

            await _signInManager.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Index", "Students");
        }

        // Email қайталанса, Identity бірден екі қате береді: DuplicateUserName және DuplicateEmail
        // (себебі UserName = Email). Сондықтан бірдей хабарлар Distinct() арқылы бір рет шығады.
        foreach (var error in result.Errors)
        {
            _logger.LogWarning("Тіркелу қатесі ({Email}): {Code} — {Description}",
                model.Email, error.Code, error.Description);
        }

        foreach (var message in result.Errors.Select(TranslateError).Distinct())
        {
            ModelState.AddModelError(string.Empty, message);
        }

        return View(model);
    }

    // ---------- Кіру ----------

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
            return View(model);

        // PasswordSignInAsync: пайдаланушыны табады, құпиясөз хэшін салыстырады,
        // дұрыс болса аутентификация cookie-ін орнатады.
        // lockoutOnFailure: true — әр қате әрекет саналады, 5 қатеден кейін аккаунт құлыпталады.
        var result = await _signInManager.PasswordSignInAsync(
            model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            _logger.LogInformation("Пайдаланушы кірді: {Email}", model.Email);

            // Тек өз сайтымыздағы адреске қайтарамыз (open redirect-тен қорғау).
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return RedirectToAction("Index", "Students");
        }

        // Аккаунт құлыпталған болса, жалпы хабардың орнына құлып туралы хабар шығарамыз.
        if (result.IsLockedOut)
        {
            _logger.LogWarning("Аккаунт құлыпталды: {Email}", model.Email);
            ModelState.AddModelError(string.Empty,
                "Тым көп қате әрекет жасалды. Аккаунт 5 минутқа құлыпталды, кейінірек қайталап көріңіз.");
            return View(model);
        }

        // Қай өріс қате екенін айтпаймыз — бұл қауіпсіздік үшін дұрыс.
        ModelState.AddModelError(string.Empty, "Email немесе құпиясөз қате");
        _logger.LogWarning("Сәтсіз кіру әрекеті: {Email}", model.Email);
        return View(model);
    }

    // ---------- Шығу ----------

    // Тек POST: GET сілтеме арқылы шығаруға болмайды (мысалы, бөтен сайттағы <img src=...> арқылы).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        _logger.LogInformation("Пайдаланушы шықты");
        return RedirectToAction("Index", "Home");
    }

    // ---------- Рұқсат жоқ ----------

    [HttpGet]
    // 7-апта түзетуі: бұрын бұл бет HTTP 200 қайтаратын (T03 тестінде байқалды).
    // Рұқсат жоқ кезде дұрыс код — 403 Forbidden, сонда браузер, тесттер және журнал оны қате ретінде таниды.
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        _logger.LogWarning("Рұқсат жоқ: {User} → {ReturnUrl}", User.Identity?.Name, Request.Query["ReturnUrl"].ToString());
        return View();
    }

    // Identity құпиясөз қателерін қазақшаға аудару.
    private static string TranslateError(IdentityError error) => error.Code switch
    {
        "DuplicateEmail" or "DuplicateUserName" =>
            "Бұл email бұрын тіркелген. Басқа email енгізіңіз немесе жүйеге кіріңіз.",
        "PasswordTooShort" => "Құпиясөз кемінде 8 таңбадан тұруы керек.",
        "PasswordRequiresDigit" => "Құпиясөзде кемінде бір сан (0-9) болуы керек.",
        "PasswordRequiresUpper" => "Құпиясөзде кемінде бір бас әріп (A-Z) болуы керек.",
        "PasswordRequiresLower" => "Құпиясөзде кемінде бір кіші әріп (a-z) болуы керек.",
        "PasswordRequiresNonAlphanumeric" => "Құпиясөзде кемінде бір арнайы таңба болуы керек.",
        "InvalidEmail" => "Email форматы дұрыс емес.",
        _ => error.Description
    };
}
