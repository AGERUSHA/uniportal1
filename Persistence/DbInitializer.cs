using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UniPortal.Domain;

namespace UniPortal.Persistence;

/// <summary>
/// Іске қосылғанда: миграцияларды қолдану (тек Development), рөлдерді, Admin-ді және тестілік студенттерді қосу.
/// Admin деректері кодта жоқ — конфигурациядан оқылады (user-secrets немесе environment variables):
///   Seed:AdminEmail, Seed:AdminPassword
/// </summary>
public static class DbInitializer
{
    public static async Task RunAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<UniPortalDbContext>();
        var env = sp.GetRequiredService<IWebHostEnvironment>();
        var config = sp.GetRequiredService<IConfiguration>();
        var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        if (env.IsDevelopment())
            await db.Database.MigrateAsync();

        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { Roles.Admin, Roles.Student })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        await EnsureAdminAsync(sp.GetRequiredService<UserManager<AppUser>>(), config, log);
        await SeedStudentsAsync(db);
    }

    private static async Task EnsureAdminAsync(UserManager<AppUser> users, IConfiguration config, ILogger log)
    {
        var email = config["Seed:AdminEmail"];
        var password = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            log.LogWarning("Seed:AdminEmail / Seed:AdminPassword берілмеген — Admin құрылмады (README қараңыз).");
            return;
        }

        if (await users.FindByEmailAsync(email) is not null)
            return;

        var admin = new AppUser { UserName = email, Email = email, FullName = "Жүйе әкімшісі", EmailConfirmed = true };
        var created = await users.CreateAsync(admin, password);
        if (!created.Succeeded)
        {
            log.LogError("Admin құрылмады: {Errors}", string.Join("; ", created.Errors.Select(e => e.Description)));
            return;
        }
        await users.AddToRoleAsync(admin, Roles.Admin);
        log.LogInformation("Admin құрылды: {Email}", email);
    }

    private static async Task SeedStudentsAsync(UniPortalDbContext db)
    {
        if (await db.Students.AnyAsync())
            return;

        // 12 жазба: бетте 5-тен → 3 бет
        var data = new (string First, string Last, string Specialty, int Course)[]
        {
            ("Ернұр", "Тұрсынов", "Есептеу техникасы", 2),
            ("Камила", "Әуезова", "Ақпараттық қауіпсіздік", 3),
            ("Бауыржан", "Сейітов", "Есептеу техникасы", 1),
            ("Диана", "Ғабитова", "Математика", 2),
            ("Арман", "Құрманов", "Ақпараттық қауіпсіздік", 4),
            ("Ләззат", "Омарова", "Физика", 1),
            ("Нұрдәулет", "Жақсылықов", "Есептеу техникасы", 3),
            ("Самал", "Бекенова", "Математика", 4),
            ("Ілияс", "Мұратов", "Физика", 2),
            ("Айым", "Тоқтарова", "Ақпараттық қауіпсіздік", 1),
            ("Рауан", "Ысқақов", "Математика", 3),
            ("Меруерт", "Сәрсенова", "Есептеу техникасы", 4),
        };

        var i = 1;
        foreach (var d in data)
        {
            db.Students.Add(new Student
            {
                FirstName = d.First, LastName = d.Last, Specialty = d.Specialty, Course = d.Course,
                Email = $"student{i++:00}@uniportal.kz"
            });
        }
        await db.SaveChangesAsync();
    }
}
