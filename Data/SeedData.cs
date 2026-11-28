// SeedData — қосымша іске қосылғанда бастапқы деректерді бір рет қосады:
//   1) Admin және Student рөлдері,
//   2) бір Admin пайдаланушы (email/құпиясөз КОДТА ЕМЕС, конфигурациядан: user-secrets),
//   3) тексеруге арналған 4 тестілік студент.
// Әр қадам алдымен "бар ма?" деп тексереді, сондықтан қайта іске қосқанда қайталанбайды.
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StudentIdentityApp.Models;

namespace StudentIdentityApp.Data;

public static class SeedData
{
    public static readonly string[] Roles = { "Admin", "Student" };

    public static async Task InitializeAsync(IServiceProvider services)
    {
        // DbContext, UserManager, RoleManager — Scoped сервистер, сондықтан жеке scope ашамыз.
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        var db = provider.GetRequiredService<AppDbContext>();
        var config = provider.GetRequiredService<IConfiguration>();
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("SeedData");

        // Миграциялар қолданылмаған болса, дерекқорды соңғы күйге келтіреміз.
        await db.Database.MigrateAsync();

        // RoleManager — рөлдерді құру, тексеру, өшіру үшін Identity сервисі (AspNetRoles кестесі).
        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
                logger.LogInformation("Рөл құрылды: {Role}", role);
            }
        }

        // UserManager — пайдаланушыны құру, құпиясөзді хэштеу және рөлге қосу үшін Identity сервисі.
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        await SeedAdminAsync(userManager, config, logger);

        await SeedStudentsAsync(db);
    }

    private static async Task SeedAdminAsync(
        UserManager<ApplicationUser> userManager, IConfiguration config, ILogger logger)
    {
        // Admin деректері user-secrets-тан оқылады (secrets.json репозиторийде жоқ).
        var email = config["AdminUser:Email"];
        var password = config["AdminUser:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("AdminUser:Email / AdminUser:Password орнатылмаған. " +
                              "Admin құрылмады. dotnet user-secrets set командасын қолданыңыз.");
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = "Admin",
                LastName = "Admin"
            };

            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
            {
                logger.LogError("Admin құрылмады: {Errors}",
                    string.Join("; ", result.Errors.Select(e => e.Description)));
                return;
            }
            logger.LogInformation("Admin пайдаланушы құрылды: {Email}", email);
        }

        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            await userManager.AddToRoleAsync(admin, "Admin");
        }
    }

    private static async Task SeedStudentsAsync(AppDbContext db)
    {
        if (await db.Students.AnyAsync())
            return;

        db.Students.AddRange(
            new Student { FullName = "Айдана Серікқызы", Group = "SE-2301", Email = "aidana@student.kz" },
            new Student { FullName = "Нұрлан Бекұлы", Group = "SE-2301", Email = "nurlan@student.kz" },
            new Student { FullName = "Мадина Асқарқызы", Group = "SE-2302", Email = "madina@student.kz" },
            new Student { FullName = "Ерлан Жұмабекұлы", Group = "SE-2302", Email = "erlan@student.kz" });

        await db.SaveChangesAsync();
    }
}
