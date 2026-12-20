using Microsoft.AspNetCore.Identity;
using tp2.Models;

namespace tp2.Data;

public static class IdentitySeeder
{
    public const string AdminRole = "Admin";
    public const string CustomerRole = "Customer";

    /// <summary>
    /// Crée les rôles Admin/Customer et le compte administrateur s'ils sont absents.
    /// Le mot de passe admin n'est JAMAIS dans le code ni dans appsettings.json :
    /// il est lu dans la configuration, alimentée par User Secrets en développement
    /// (dotnet user-secrets set "Seed:AdminPassword" "...") ou par la variable
    /// d'environnement Seed__AdminPassword en production.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(IdentitySeeder));

        foreach (var role in new[] { AdminRole, CustomerRole })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var adminEmail = configuration["Seed:AdminEmail"] ?? "admin@cinema.local";
        var adminPassword = configuration["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(adminPassword))
        {
            logger.LogWarning("Seed:AdminPassword absent (User Secrets / variable d'environnement) : compte admin non créé.");
            return;
        }

        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true, City = "Tunis" };
            var result = await userManager.CreateAsync(admin, adminPassword);
            if (!result.Succeeded)
            {
                logger.LogError("Création de l'admin impossible : {Errors}",
                    string.Join(", ", result.Errors.Select(error => error.Description)));
                return;
            }
        }

        if (!await userManager.IsInRoleAsync(admin, AdminRole))
            await userManager.AddToRoleAsync(admin, AdminRole);
    }
}
