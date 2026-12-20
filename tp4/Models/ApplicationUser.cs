using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace tp2.Models;

public class ApplicationUser : IdentityUser
{
    [StringLength(100)]
    public string? City { get; set; }

    /// <summary>
    /// Identifiant du Customer dans RentalDb. Simple référence logique : aucune clé
    /// étrangère n'est possible car Customer vit dans une autre base (SQL Server ne
    /// gère pas de contrainte FK entre deux bases).
    /// </summary>
    public int? CustomerId { get; set; }
}
