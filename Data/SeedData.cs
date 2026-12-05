// SeedData — қосымша іске қосылғанда бастапқы деректерді бір рет қосады:
//   1) Admin және Student рөлдері,
//   2) бір Admin пайдаланушы (email/құпиясөз КОДТА ЕМЕС, конфигурациядан: user-secrets),
//   3) тексеруге арналған 13 тестілік студент (пагинация 3 бет болуы үшін).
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

        // Миграция: тек Development ортасында автоматты түрде қолданылады (ыңғайлы болу үшін).
        // Production-да миграцияны қосымша өзі ІСТЕМЕЙДІ: алдымен резервтік көшірме жасалып,
        // dotnet ef database update қолмен орындалуы керек (README → «Дерекқор және жариялау»).
        var env = provider.GetRequiredService<IWebHostEnvironment>();
        if (env.IsDevelopment())
        {
            await db.Database.MigrateAsync();
        }
        else
        {
            var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
            if (pending.Count > 0)
            {
                logger.LogCritical("Дерекқорға {Count} миграция қолданылмаған ({Names}). " +
                                   "Seed өткізілді. Алдымен резервтік көшірме жасап, dotnet ef database update орындаңыз.",
                    pending.Count, string.Join(", ", pending));
                return;
            }
        }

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
        // 6-апта миграциясынан кейін ескі жазбаларда FirstName бос қалады (FullName бағаны алынды).
        // Ондай жазбаларды өшіріп, жаңа құрылымдағы тестілік студенттерді қосамыз.
        var broken = await db.Students.Where(s => s.FirstName == "").ToListAsync();
        if (broken.Count > 0)
        {
            db.Students.RemoveRange(broken);
            await db.SaveChangesAsync();
        }

        // Пагинацияны тексеру үшін 13 студент: әр бетте 5-тен, барлығы 3 бет.
        var seed = new[]
        {
            new Student { FirstName = "Айдана", LastName = "Серікқызы", Specialty = "Ақпараттық жүйелер", Group = "ИСК-241", Email = "aidana@student.kz" },
            new Student { FirstName = "Нұрлан", LastName = "Бекұлы", Specialty = "Ақпараттық жүйелер", Group = "ИСК-241", Email = "nurlan@student.kz" },
            new Student { FirstName = "Мадина", LastName = "Асқарқызы", Specialty = "Информатика", Group = "ИНФ-242", Email = "madina@student.kz" },
            new Student { FirstName = "Ерлан", LastName = "Жұмабекұлы", Specialty = "Информатика", Group = "ИНФ-242", Email = "erlan@student.kz" },
            new Student { FirstName = "Әсел", LastName = "Нұрланқызы", Specialty = "Бағдарламалық инженерия", Group = "БИ-231", Email = "asel@student.kz" },
            new Student { FirstName = "Данияр", LastName = "Қайратұлы", Specialty = "Бағдарламалық инженерия", Group = "БИ-231", Email = "daniyar@student.kz" },
            new Student { FirstName = "Аружан", LastName = "Талғатқызы", Specialty = "Киберқауіпсіздік", Group = "КБ-241", Email = "aruzhan@student.kz" },
            new Student { FirstName = "Темірлан", LastName = "Сағатұлы", Specialty = "Киберқауіпсіздік", Group = "КБ-241", Email = "temirlan@student.kz" },
            new Student { FirstName = "Жансая", LastName = "Ермекқызы", Specialty = "Ақпараттық жүйелер", Group = "ИСК-242", Email = "zhansaya@student.kz" },
            new Student { FirstName = "Әлихан", LastName = "Болатұлы", Specialty = "Информатика", Group = "ИНФ-241", Email = "alikhan@student.kz" },
            new Student { FirstName = "Гүлнұр", LastName = "Маратқызы", Specialty = "Бағдарламалық инженерия", Group = "БИ-232", Email = "gulnur@student.kz" },
            new Student { FirstName = "Санжар", LastName = "Әбділұлы", Specialty = "Киберқауіпсіздік", Group = "КБ-242", Email = "sanzhar@student.kz" },
            new Student { FirstName = "Інкәр", LastName = "Данақызы", Specialty = "Ақпараттық жүйелер", Group = "ИСК-241", Email = "inkar@student.kz" }
        };

        // Кесте бос болса ғана қосамыз (Admin өшірген студенттер қайта пайда болмауы үшін).
        if (await db.Students.AnyAsync())
            return;

        db.Students.AddRange(seed);
        await db.SaveChangesAsync();
    }
}
