using tp2.Models;

namespace tp2.Services;

/// <summary>
/// Lien entre un compte Identity (AppIdentityDb) et un Customer (RentalDb).
/// Stratégie retenue (Q8) : création paresseuse et idempotente du Customer.
/// </summary>
public interface ICustomerAccountService
{
    /// <summary>Renvoie l'Id du Customer de l'utilisateur, en le créant si besoin.</summary>
    Task<int> EnsureCustomerAsync(ApplicationUser user, string? displayName = null);
}
