using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using MongoDB.Driver;
using tp2.Data;
using tp2.Models;
using tp2.Repositories;
using tp2.Services;
using tp2.ViewModels;

namespace tp2.Controllers;

// Controller → Service → Repository → DbContext : aucun DbContext n'est référencé ici.
// II.4 : lecture anonyme, gestion du catalogue réservée au rôle Admin.
[Authorize(Roles = IdentitySeeder.AdminRole)]
public class MovieController(
    IMovieService movieService,
    ICustomerService customerService,
    IRentalService rentalService,
    IReviewRepository reviews) : Controller
{
    [AllowAnonymous]
    public async Task<IActionResult> Index(string sortOrder = "id", int page = 1, int pageSize = 5)
    {
        var result = await movieService.GetPagedAsync(sortOrder, page, pageSize);
        ViewBag.SortOrder = sortOrder;
        ViewBag.Page = result.Page;
        ViewBag.PageSize = result.PageSize;
        ViewBag.TotalPages = result.TotalPages;
        return View(result.Items);
    }

    // I.4 : films d'un genre choisi par l'utilisateur (+ disponibles, triés, paginés).
    [AllowAnonymous]
    public async Task<IActionResult> ParGenre(int? genreId, bool onlyAvailable = false,
        string sortOrder = "name", int page = 1, int pageSize = 5)
    {
        var genres = await movieService.GetGenresAsync();
        PagedResult<Movie> movies;
        if (genreId is null)
            movies = new PagedResult<Movie> { Items = [], Page = 1, PageSize = pageSize };
        else if (onlyAvailable)
            movies = await movieService.GetAvailableByGenrePagedAsync(genreId.Value, sortOrder, page, pageSize);
        else
        {
            var list = await movieService.GetByGenreAsync(genreId.Value);
            movies = new PagedResult<Movie> { Items = list, Page = 1, PageSize = Math.Max(1, list.Count), TotalItems = list.Count };
        }

        return View(new MoviesByGenreVm
        {
            GenreId = genreId,
            OnlyAvailable = onlyAvailable,
            SortOrder = sortOrder,
            Genres = new SelectList(genres, nameof(Genre.Id), nameof(Genre.Name), genreId),
            Movies = movies
        });
    }

    [AllowAnonymous]
    public Task<IActionResult> Details(int id) => ShowDetailsAsync(id, new MovieReviewInput());

    [HttpPost]
    [Authorize] // tout utilisateur connecté peut donner un avis
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int id, [Bind(Prefix = "Review")] MovieReviewInput input)
    {
        if (!ModelState.IsValid)
            return await ShowDetailsAsync(id, input);

        if (!await movieService.ExistsAsync(id))
            return NotFound();

        var tags = input.Tags?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(HttpContext.RequestAborted);
        timeout.CancelAfter(TimeSpan.FromSeconds(3));
        try
        {
            await reviews.AddAsync(new MovieReview
            {
                MovieId = id,
                Rating = input.Rating!.Value,
                Comment = input.Comment?.Trim(),
                Tags = tags is { Length: > 0 } ? tags : null,
                Spoiler = input.Spoiler ? true : null,
                Language = input.Language?.Trim()
            }, timeout.Token);
        }
        catch (Exception exception) when (IsReviewFailure(exception, timeout.Token))
        {
            ModelState.AddModelError("Review", "L’avis n’a pas pu être enregistré.");
            return await ShowDetailsAsync(id, input);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> ShowDetailsAsync(int id, MovieReviewInput input)
    {
        var movie = await movieService.GetDetailsAsync(id);
        if (movie is null)
            return NotFound();

        if (movie.IsAvailable)
        {
            var customers = await customerService.GetAllAsync();
            ViewBag.Customers = new SelectList(customers, nameof(Customer.Id), nameof(Customer.Name));
        }

        List<MovieReview> movieReviews = [];
        var reviewsUnavailable = false;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(HttpContext.RequestAborted);
        timeout.CancelAfter(TimeSpan.FromSeconds(3));
        try
        {
            movieReviews = await reviews.GetByMovieAsync(id, timeout.Token);
        }
        catch (Exception exception) when (IsReviewFailure(exception, timeout.Token))
        {
            reviewsUnavailable = true;
        }

        return View(nameof(Details), new MovieDetailsViewModel
        {
            Movie = movie,
            Reviews = movieReviews,
            AverageRating = movieReviews.Count == 0 ? null : movieReviews.Average(review => review.Rating),
            ReviewsUnavailable = reviewsUnavailable,
            Review = input
        });
    }

    private bool IsReviewFailure(Exception exception, CancellationToken timeout)
        => exception is MongoException or TimeoutException
            || (exception is OperationCanceledException && timeout.IsCancellationRequested
                && !HttpContext.RequestAborted.IsCancellationRequested);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var error = customerId <= 0
            ? "Sélectionnez un client valide."
            : await rentalService.RentAsync(id, customerId);
        if (error is not null)
            TempData["RentalError"] = error;

        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Create()
    {
        await LoadGenresAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        await ValidateGenreAsync(movie.GenreId);
        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        await movieService.CreateAsync(movie);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var movie = await movieService.GetDetailsAsync(id);
        if (movie is null)
            return NotFound();

        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Name,GenreId")] Movie input)
    {
        await ValidateGenreAsync(input.GenreId);
        if (!ModelState.IsValid)
        {
            input.Id = id;
            await LoadGenresAsync(input.GenreId);
            return View(input);
        }

        return await movieService.UpdateAsync(id, input.Name, input.GenreId)
            ? RedirectToAction(nameof(Index))
            : NotFound();
    }

    public async Task<IActionResult> Delete(int id)
    {
        var movie = await movieService.GetDetailsAsync(id);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost, ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await movieService.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadGenresAsync(int? selectedId = null)
    {
        var genres = await movieService.GetGenresAsync();
        ViewBag.Genres = new SelectList(genres, nameof(Genre.Id), nameof(Genre.Name), selectedId);
    }

    private async Task ValidateGenreAsync(int genreId)
    {
        if (ModelState.GetFieldValidationState(nameof(Movie.GenreId)) != ModelValidationState.Invalid
            && !await movieService.GenreExistsAsync(genreId))
        {
            ModelState.AddModelError(nameof(Movie.GenreId), "Sélectionnez un genre valide.");
        }
    }
}
