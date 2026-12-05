// AppDbContext — дерекқормен жұмыс істейтін EF Core контексті.
// IdentityDbContext<ApplicationUser> қолданғандықтан, Identity кестелері
// (AspNetUsers, AspNetRoles, AspNetUserRoles т.б.) автоматты түрде қосылады.
// Оған қоса өзіміздің Students кестесін DbSet арқылы қосамыз.
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StudentIdentityApp.Models;

namespace StudentIdentityApp.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Student> Students => Set<Student>();

    // LINQ ішінде қолданылады, SQL-де kz_lower(...) болып орындалады (SqliteUnicodeInterceptor тіркейді).
    // C#-та тікелей шақыруға арналмаған.
    public static string KzLower(string value) => throw new NotSupportedException();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // base шақыруы міндетті: Identity кестелерінің кілттері мен индекстері осында бапталады.
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(u =>
        {
            u.Property(x => x.FirstName).HasMaxLength(50);
            u.Property(x => x.LastName).HasMaxLength(50);
        });

        builder.HasDbFunction(typeof(AppDbContext).GetMethod(nameof(KzLower), new[] { typeof(string) })!)
               .HasName("kz_lower");
    }
}
