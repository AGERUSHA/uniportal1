using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using UniPortal.Domain;

namespace UniPortal.Persistence;

public class UniPortalDbContext : IdentityDbContext<AppUser>
{
    public UniPortalDbContext(DbContextOptions<UniPortalDbContext> options) : base(options) { }

    public DbSet<Student> Students => Set<Student>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Identity кестелері

        builder.Entity<Student>(e =>
        {
            e.HasIndex(s => s.SearchKey);
            e.HasIndex(s => new { s.LastName, s.Id });
        });
    }

    /// <summary>Сақтау алдында әр қосылған/өзгерген студенттің SearchKey мәні жаңартылады.</summary>
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<Student>()
                     .Where(e => e.State is EntityState.Added or EntityState.Modified))
        {
            entry.Entity.RefreshSearchKey();
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
