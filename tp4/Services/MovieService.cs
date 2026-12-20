using Microsoft.EntityFrameworkCore;
using tp2.Models;
using tp2.Repositories;
using tp2.ViewModels;

namespace tp2.Services;

public class MovieService(
    IMovieRepository movies,
    IGenericRepository<Genre> genres,
    IUnitOfWork unitOfWork) : IMovieService
{
    // ---------- I.4 ----------

    // 1. Films du genre choisi par l'utilisateur (liste déroulante).
    public Task<List<Movie>> GetByGenreAsync(int genreId)
        => movies.Query().AsNoTracking()
            .Include(movie => movie.Genre)
            .Where(movie => movie.GenreId == genreId)
            .OrderBy(movie => movie.Name)
            .ToListAsync();

    // 2. Tous les films par nom croissant, puis par genre.
    public Task<List<Movie>> GetAllOrderedByNameThenGenreAsync()
        => movies.Query().AsNoTracking()
            .Include(movie => movie.Genre)
            .OrderBy(movie => movie.Name)
            .ThenBy(movie => movie.Genre!.Name)
            .ToListAsync();

    // 3. Films par GenreId (délégué au repository spécifique).
    public Task<List<Movie>> GetByGenreIdAsync(int genreId) => movies.GetByGenreAsync(genreId);

    // 4. Films disponibles d'un genre, triés et paginés.
    public async Task<PagedResult<Movie>> GetAvailableByGenrePagedAsync(int genreId, string sortOrder, int page, int pageSize)
    {
        var query = BuildAvailableByGenreQuery(genreId, sortOrder);
        return await ToPagedAsync(query, page, pageSize);
    }

    /// <summary>Requête n°4 non exécutée (exposée pour ToQueryString()).</summary>
    public IQueryable<Movie> BuildAvailableByGenreQuery(int genreId, string sortOrder)
    {
        var query = movies.Query().AsNoTracking()
            .Include(movie => movie.Genre)
            .Where(movie => movie.IsAvailable && movie.GenreId == genreId);
        return Sort(query, sortOrder);
    }

    // ---------- Catalogue ----------

    public async Task<PagedResult<Movie>> GetPagedAsync(string sortOrder, int page, int pageSize)
        => await ToPagedAsync(Sort(movies.Query().AsNoTracking().Include(movie => movie.Genre), sortOrder), page, pageSize);

    public Task<Movie?> GetDetailsAsync(int id)
        => movies.Query().AsNoTracking().Include(movie => movie.Genre)
            .SingleOrDefaultAsync(movie => movie.Id == id);

    public Task<bool> ExistsAsync(int id) => movies.Query().AnyAsync(movie => movie.Id == id);

    public Task<List<Genre>> GetGenresAsync()
        => genres.Query().AsNoTracking().OrderBy(genre => genre.Name).ToListAsync();

    public Task<bool> GenreExistsAsync(int genreId) => genres.Query().AnyAsync(genre => genre.Id == genreId);

    public async Task CreateAsync(Movie movie)
    {
        movie.IsAvailable = true;
        await movies.AddAsync(movie);
        await unitOfWork.SaveCatalogChangesAsync();
    }

    public async Task<bool> UpdateAsync(int id, string name, int genreId)
    {
        var movie = await movies.GetByIdAsync(id);
        if (movie is null)
            return false;

        movie.Name = name;
        movie.GenreId = genreId;
        await unitOfWork.SaveCatalogChangesAsync();
        return true;
    }

    public async Task DeleteAsync(int id)
    {
        var movie = await movies.GetByIdAsync(id);
        if (movie is null)
            return;
        movies.Remove(movie);
        await unitOfWork.SaveCatalogChangesAsync();
    }

    // ---------- helpers ----------

    private static IQueryable<Movie> Sort(IQueryable<Movie> query, string sortOrder) => sortOrder switch
    {
        "id" => query.OrderBy(movie => movie.Id),
        "id_desc" => query.OrderByDescending(movie => movie.Id),
        "name_desc" => query.OrderByDescending(movie => movie.Name).ThenBy(movie => movie.Id),
        "genre" => query.OrderBy(movie => movie.Genre!.Name).ThenBy(movie => movie.Name),
        "genre_desc" => query.OrderByDescending(movie => movie.Genre!.Name).ThenBy(movie => movie.Name),
        _ => query.OrderBy(movie => movie.Name).ThenBy(movie => movie.Id)
    };

    private static async Task<PagedResult<Movie>> ToPagedAsync(IQueryable<Movie> query, int page, int pageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<Movie> { Items = items, Page = page, PageSize = pageSize, TotalItems = total };
    }
}
