using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using tp2.Models;

namespace tp2.Data;

/// <summary>
/// Contexte dédié à l'authentification (Q6) : comptes, rôles, claims, logins.
/// Le catalogue et les locations gardent chacun leur propre contexte.
/// </summary>
public class AppIdentityDbContext(DbContextOptions<AppIdentityDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema("identity");
        builder.Entity<ApplicationUser>().HasIndex(user => user.CustomerId);
    }
}
