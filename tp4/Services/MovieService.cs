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

    // ---------- I.5 ----------

    // 5. Projection : seules les données utiles à la vue sortent de la base.
    public Task<List<MovieListItemVm>> GetMovieListAsync()
        => movies.Query().AsNoTracking()
            .OrderBy(movie => movie.Name)
            .Select(movie => new MovieListItemVm(movie.Name, movie.Genre!.Name, movie.IsAvailable))
            .ToListAsync();

    // 6. Nombre de films par genre (GroupBy traduit en GROUP BY SQL), puis fusion avec
    //    la liste complète des genres pour inclure ceux qui n'ont aucun film (0).
    public async Task<List<GenreCountVm>> GetMovieCountByGenreAsync()
    {
        var counts = await movies.Query()
            .GroupBy(movie => movie.GenreId)
            .Select(group => new { GenreId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(entry => entry.GenreId, entry => entry.Count);

        var allGenres = await genres.Query().AsNoTracking()
            .Select(genre => new { genre.Id, genre.Name })
            .ToListAsync();

        return allGenres
            .Select(genre => new GenreCountVm(genre.Id, genre.Name, counts.GetValueOrDefault(genre.Id)))
            .OrderByDescending(entry => entry.MovieCount)
            .ThenBy(entry => entry.GenreName)
            .ToList();
    }

    // 7. Filtres optionnels composés dynamiquement sur un IQueryable (exécution différée).
    public Task<List<MovieListItemVm>> SearchAsync(string? keyword, int? genreId, bool onlyAvailable)
    {
        IQueryable<Movie> query = movies.Query().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim().ToLower();
            query = query.Where(movie => movie.Name.ToLower().Contains(term)); // insensible à la casse
        }
        if (genreId is not null)
            query = query.Where(movie => movie.GenreId == genreId);
        if (onlyAvailable)
            query = query.Where(movie => movie.IsAvailable);

        return query
            .OrderBy(movie => movie.Name)
            .Select(movie => new MovieListItemVm(movie.Name, movie.Genre!.Name, movie.IsAvailable))
            .ToListAsync();
    }

    // 8. Un genre est supprimable s'il ne contient aucun film.
    public async Task<bool> CanDeleteGenreAsync(int genreId)
    {
        // Any : existe-t-il un film de ce genre ?
        var hasMovies = await movies.Query().AnyAsync(movie => movie.GenreId == genreId);
        // All : équivalent logique, tous les films sont d'un autre genre.
        var allOtherGenre = await movies.Query().AllAsync(movie => movie.GenreId != genreId);
        return !hasMovies && allOtherGenre;
    }

    // SQL de la requête n°4 : version différée (Where/OrderBy/Skip/Take traduits en SQL)
    // vs version avec ToList() trop tôt (tout le catalogue est chargé, le reste en mémoire).
    public SqlComparisonVm GetAvailableByGenreSql(int genreId, string sortOrder, int page, int pageSize)
    {
        var deferred = BuildAvailableByGenreQuery(genreId, sortOrder)
            .Skip((page - 1) * pageSize).Take(pageSize);

        // Version volontairement mauvaise : la requête est exécutée dès ToList().
        var prematureSource = movies.Query().AsNoTracking().Include(movie => movie.Genre);
        _ = prematureSource.ToList()                       // <-- exécution immédiate (SELECT de tout le catalogue)
            .Where(movie => movie.IsAvailable && movie.GenreId == genreId)
            .OrderBy(movie => movie.Name)
            .Skip((page - 1) * pageSize).Take(pageSize)    // LINQ to Objects, en mémoire
            .ToList();

        return new SqlComparisonVm(deferred.ToQueryString(), prematureSource.ToQueryString());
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
