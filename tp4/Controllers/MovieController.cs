using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using tp2.Data;
using tp2.Repositories;
using tp2.Models;
using tp2.Services;
using tp2.ViewModels;

namespace tp2.Controllers;

public class MovieController : Controller
{
    private readonly CatalogDbContext _db;
    private readonly RentalDbContext _rentals;
    private readonly RentalService _rentalService;
    private readonly MovieReviewRepository _reviews;

    public MovieController(CatalogDbContext db, RentalDbContext rentals, RentalService rentalService,
        MovieReviewRepository reviews)
    {
        _db = db;
        _rentals = rentals;
        _rentalService = rentalService;
        _reviews = reviews;
    }

    public async Task<IActionResult> Index(string sortOrder = "id", int page = 1, int pageSize = 5)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);

        IQueryable<Movie> query = _db.Movies.AsNoTracking().Include(movie => movie.Genre);
        var totalItems = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        query = sortOrder switch
        {
            "id_desc" => query.OrderByDescending(movie => movie.Id),
            "name" => query.OrderBy(movie => movie.Name).ThenBy(movie => movie.Id),
            "name_desc" => query.OrderByDescending(movie => movie.Name).ThenBy(movie => movie.Id),
            "genre" => query.OrderBy(movie => movie.Genre!.Name).ThenBy(movie => movie.Id),
            "genre_desc" => query.OrderByDescending(movie => movie.Genre!.Name).ThenBy(movie => movie.Id),
            _ => query.OrderBy(movie => movie.Id)
        };

        var movies = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewBag.SortOrder = sortOrder;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.TotalPages = totalPages;
        return View(movies);
    }

    public Task<IActionResult> Details(int id) => ShowDetailsAsync(id, new MovieReviewInput());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int id, [Bind(Prefix = "Review")] MovieReviewInput input)
    {
        if (!ModelState.IsValid)
            return await ShowDetailsAsync(id, input);

        if (!await _db.Movies.AnyAsync(movie => movie.Id == id))
            return NotFound();

        var tags = input.Tags?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(HttpContext.RequestAborted);
        timeout.CancelAfter(TimeSpan.FromSeconds(3));
        try
        {
            await _reviews.AddAsync(new MovieReview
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
        var movie = await _db.Movies.AsNoTracking().Include(movie => movie.Genre)
            .SingleOrDefaultAsync(movie => movie.Id == id);
        if (movie is null)
            return NotFound();

        if (movie.IsAvailable)
        {
            var customers = await _rentals.Customers.AsNoTracking()
                .OrderBy(customer => customer.Name).ThenBy(customer => customer.Id)
                .Select(customer => new { customer.Id, customer.Name }).ToListAsync();
            ViewBag.Customers = new SelectList(customers, nameof(Customer.Id), nameof(Customer.Name));
        }

        List<MovieReview> reviews = [];
        var reviewsUnavailable = false;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(HttpContext.RequestAborted);
        timeout.CancelAfter(TimeSpan.FromSeconds(3));
        try
        {
            reviews = await _reviews.GetByMovieAsync(id, timeout.Token);
        }
        catch (Exception exception) when (IsReviewFailure(exception, timeout.Token))
        {
            reviewsUnavailable = true;
        }

        return View(nameof(Details), new MovieDetailsViewModel
        {
            Movie = movie,
            Reviews = reviews,
            AverageRating = reviews.Count == 0 ? null : reviews.Average(review => review.Rating),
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
            : await _rentalService.RentAsync(id, customerId);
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

        movie.IsAvailable = true;
        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is null)
            return NotFound();

        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Name,GenreId")] Movie input)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is null)
            return NotFound();

        await ValidateGenreAsync(input.GenreId);
        if (!ModelState.IsValid)
        {
            input.Id = id;
            await LoadGenresAsync(input.GenreId);
            return View(input);
        }

        movie.Name = input.Name;
        movie.GenreId = input.GenreId;
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException) when (!_db.Movies.Any(movie => movie.Id == id))
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _db.Movies.AsNoTracking().Include(movie => movie.Genre)
            .SingleOrDefaultAsync(movie => movie.Id == id);
        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost, ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _db.Movies.Where(movie => movie.Id == id).ExecuteDeleteAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadGenresAsync(int? selectedId = null)
    {
        var genres = await _db.Genres.AsNoTracking().OrderBy(genre => genre.Name).ToListAsync();
        ViewBag.Genres = new SelectList(genres, nameof(Genre.Id), nameof(Genre.Name), selectedId);
    }

    private async Task ValidateGenreAsync(int genreId)
    {
        if (ModelState.GetFieldValidationState(nameof(Movie.GenreId)) != ModelValidationState.Invalid
            && !await _db.Genres.AnyAsync(genre => genre.Id == genreId))
        {
            ModelState.AddModelError(nameof(Movie.GenreId), "Sélectionnez un genre valide.");
        }
    }
}
