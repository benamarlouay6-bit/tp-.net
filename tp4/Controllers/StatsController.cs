using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using tp2.Data;
using tp2.Services;

namespace tp2.Controllers;

// Page de démonstration des requêtes LINQ avancées (I.5).
[Authorize(Roles = IdentitySeeder.AdminRole)]
public class StatsController(IMovieService movieService, IRentalService rentalService,
    ConcurrencyDemoService concurrencyDemo) : Controller
{
    public async Task<IActionResult> Index(string? keyword, int? genreId, bool onlyAvailable = false, int customerId = 1)
    {
        ViewBag.MovieList = await movieService.GetMovieListAsync();
        ViewBag.CountByGenre = await movieService.GetMovieCountByGenreAsync();
        ViewBag.Search = await movieService.SearchAsync(keyword, genreId, onlyAvailable);
        ViewBag.Keyword = keyword;
        var canDelete = new List<(string Genre, bool CanDelete)>();
        foreach (var genre in await movieService.GetGenresAsync()) // séquentiel : un DbContext n'est pas thread-safe
            canDelete.Add((genre.Name, await movieService.CanDeleteGenreAsync(genre.Id)));
        ViewBag.CanDelete = canDelete;
        ViewBag.CustomerId = customerId;
        ViewBag.History = await rentalService.GetRentalHistoryAsync(customerId);
        ViewBag.LastRentals = await rentalService.GetLastRentalsAsync(customerId, 3);
        ViewBag.MostRented = await rentalService.GetMostRentedMoviesAsync(5);
        ViewBag.NeverRented = await rentalService.GetNeverRentedMoviesAsync();
        ViewBag.Average = await rentalService.GetAverageRentalsPerCustomerAsync();
        return View();
    }

    // Q10 : simulation de deux locations simultanées du même film.
    public async Task<IActionResult> Concurrency(int movieId = 3)
        => Content(string.Join(Environment.NewLine, await concurrencyDemo.RunAsync(movieId)));

    // Q4 : démonstration de l'échec d'un join entre deux DbContext.
    public async Task<IActionResult> CrossJoin(int customerId = 1)
    {
        try
        {
            await ((RentalService)rentalService).GetRentalHistoryWithCrossContextJoinAsync(customerId);
            return Content("Aucune erreur");
        }
        catch (InvalidOperationException exception)
        {
            return Content($"{exception.GetType().Name}: {exception.Message}");
        }
    }

    // Requête n°4 : SQL généré (ToQueryString) — version différée vs ToList() trop tôt.
    public IActionResult Sql(int genreId = 4, string sortOrder = "name", int page = 2, int pageSize = 1)
        => View(movieService.GetAvailableByGenreSql(genreId, sortOrder, page, pageSize));
}
