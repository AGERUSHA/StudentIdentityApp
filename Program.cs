// Program.cs — қосымшаның кіру нүктесі.
// Мұнда сервистер тіркеледі (DbContext, Identity, cookie баптаулары)
// және HTTP сұраныс өңдеу тізбегі (middleware pipeline) құрылады.
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.WebEncoders;
using Microsoft.EntityFrameworkCore;
using StudentIdentityApp.Data;
using StudentIdentityApp.Models;
using StudentIdentityApp.Services;

var builder = WebApplication.CreateBuilder(args);

// 1) Дерекқор: SQLite, жол appsettings.json ішіндегі "DefaultConnection"-нан алынады.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection"))
           // kz_lower() функциясын тіркейді: кириллицамен регистрге тәуелсіз іздеу үшін
           .AddInterceptors(new SqliteUnicodeInterceptor()));

// 2) Identity: пайдаланушы (ApplicationUser) және рөл (IdentityRole) түрлері.
//    UserManager, SignInManager, RoleManager сервистері осы жерде тіркеледі.
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Құпиясөз талаптары
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        // Identity әдепкі бойынша арнайы таңбаны (!@#) да талап етеді; тапсырмада ол жоқ, сондықтан өшіреміз.
        options.Password.RequireNonAlphanumeric = false;

        // Бір email-мен екі рет тіркелуге болмайды
        options.User.RequireUniqueEmail = true;

        // Lockout: 5 қате құпиясөзден кейін аккаунт 5 минутқа құлыпталады (құпиясөзді таңдап табудан қорғау).
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddEntityFrameworkStores<AppDbContext>() // пайдаланушылар мен рөлдер AppDbContext арқылы сақталады
    .AddDefaultTokenProviders();              // құпиясөзді қалпына келтіру т.б. токендер үшін

// 3) Cookie: кірмеген пайдаланушы Login бетіне, рұқсаты жоқ пайдаланушы AccessDenied бетіне жіберіледі.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddControllersWithViews();

// 6-апта: аватар жүктеу сервисі.
builder.Services.AddScoped<ImageUploadService>();

// Сұраныс өлшемінің жалпы шегі 5 МБ. Аватар үшін 2 МБ шегін ImageUploadService өзі тексереді:
// сонда 2-5 МБ файл келсе, қате беті емес, формада түсінікті хабар шығады.
const long maxRequestSize = 5 * 1024 * 1024;
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = maxRequestSize);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = maxRequestSize);

// Қазақ/орыс әріптері HTML-де &#x...; түрінде емес, қалыпты күйде шықсын.
builder.Services.Configure<WebEncoderOptions>(o =>
    o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

var app = builder.Build();

// 4) Seed: қосымша іске қосылғанда рөлдер, Admin және тестілік студенттер бір рет қосылады.
//    Миграцияны тек Development-та автоматты қолданады; Production-да миграция қолмен жасалады (README).
await SeedData.InitializeAsync(app.Services);

// 5) Қателерді өңдеу.
//    Development: толық ақпарат (Stack Trace) тек әзірлеушіге, өз компьютерінде.
//    Production: пайдаланушыға тек қысқа хабар және RequestId (/Home/Error),
//    толық мәлімет ILogger арқылы журналға жазылады. HSTS — браузерге тек HTTPS қолдануды айтады.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// 7-апта түзетуі (T16): шектен үлкен сұраныс Kestrel деңгейінде үзіледі және бұрын журналда
// ештеңе қалмайтын (Information деңгейінде көрінбейді). Енді мұндай сұраныс Warning болып жазылады.
app.Use(async (context, next) =>
{
    if (context.Request.ContentLength > maxRequestSize)
    {
        app.Logger.LogWarning("Сұраныс шектен үлкен: {Method} {Path}, {Size} байт (шек {Limit} байт)",
            context.Request.Method, context.Request.Path, context.Request.ContentLength, maxRequestSize);
    }
    await next();
});

// uploads бумасынан тек суреттер беріледі. Біреу .html, .js, .exe т.б. файлды сол жерге
// салып үлгерсе де, сервер оны ашпайды (404). Орындалатын скрипт файлдарына рұқсат жоқ.
app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    if (path.StartsWithSegments("/uploads"))
    {
        var extension = Path.GetExtension(path.Value ?? string.Empty).ToLowerInvariant();
        if (!ImageUploadService.AllowedExtensions.Contains(extension))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    }
    await next();
});

app.UseStaticFiles();

app.UseRouting();

// Маңызды рет: алдымен "сен кімсің?" (Authentication), содан кейін "саған рұқсат бар ма?" (Authorization).
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
