using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using tp2.Models;
using tp2.Services;
using tp2.ViewModels;

namespace tp2.Controllers;

// II.5 : louer un film / Mes locations — réservé aux utilisateurs authentifiés.
[Authorize]
public class RentalController(
    IRentalService rentalService,
    ICustomerAccountService customerAccounts,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpPost("/Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        if (customerId is null)
            return Challenge();

        var outcome = await rentalService.RentAsync(movieId, customerId.Value);
        switch (outcome)
        {
            case RentOutcome.Success:
                TempData["RentalSuccess"] = "Location enregistrée.";
                return RedirectToAction(nameof(MesLocations));
            case RentOutcome.MovieNotFound:
                return NotFound();
            case RentOutcome.MovieUnavailable:
                TempData["RentalError"] = "Ce film est déjà loué : il n’est plus disponible.";
                break;
            case RentOutcome.ConcurrencyConflict:
                TempData["RentalError"] = "Un autre client vient de louer ce film. Réessayez plus tard.";
                break;
        }
        return RedirectToAction("Details", "Movie", new { id = movieId });
    }

    public async Task<IActionResult> MesLocations()
    {
        var customerId = await GetCurrentCustomerIdAsync();
        if (customerId is null)
            return Challenge();
        return View(await rentalService.GetRentalHistoryAsync(customerId.Value));
    }

    // Q11 : détails d'une location.
    public async Task<IActionResult> Details(int id)
    {
        var customerId = await GetCurrentCustomerIdAsync();
        if (customerId is null)
            return Challenge();
        var rental = await rentalService.GetRentalDetailsAsync(id, customerId.Value);
        return rental is null ? NotFound() : View(rental);
    }

    private async Task<int?> GetCurrentCustomerIdAsync()
    {
        var userId = userManager.GetUserId(User);
        var user = userId is null ? null : await userManager.FindByIdAsync(userId);
        if (user is null)
            return null;
        // Création paresseuse du Customer si l'inscription n'a pas pu le créer (Q8).
        return await customerAccounts.EnsureCustomerAsync(user);
    }
}
