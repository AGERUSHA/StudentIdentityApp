// Program.cs — қосымшаның кіру нүктесі.
// Мұнда сервистер тіркеледі (DbContext, Identity, cookie баптаулары)
// және HTTP сұраныс өңдеу тізбегі (middleware pipeline) құрылады.
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.WebEncoders;
using Microsoft.EntityFrameworkCore;
using StudentIdentityApp.Data;
using StudentIdentityApp.Models;

var builder = WebApplication.CreateBuilder(args);

// 1) Дерекқор: SQLite, жол appsettings.json ішіндегі "DefaultConnection"-нан алынады.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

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

// Қазақ/орыс әріптері HTML-де &#x...; түрінде емес, қалыпты күйде шықсын.
builder.Services.Configure<WebEncoderOptions>(o =>
    o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

var app = builder.Build();

// 4) Seed: қосымша іске қосылғанда рөлдер, Admin және тестілік студенттер бір рет қосылады.
await SeedData.InitializeAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Маңызды рет: алдымен "сен кімсің?" (Authentication), содан кейін "саған рұқсат бар ма?" (Authorization).
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
