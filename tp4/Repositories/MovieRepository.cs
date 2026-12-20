using Microsoft.EntityFrameworkCore;
using tp2.Data;
using tp2.Models;

namespace tp2.Repositories;

public class MovieRepository(CatalogDbContext catalog, RentalDbContext rental)
    : GenericRepository<Movie>(catalog, rental), IMovieRepository
{
    public Task<List<Movie>> GetByGenreAsync(int genreId, CancellationToken cancellationToken = default)
        => Set.AsNoTracking()
            .Include(movie => movie.Genre)
            .Where(movie => movie.GenreId == genreId)
            .ToListAsync(cancellationToken);

    public Task<List<Movie>> GetAvailableAsync(CancellationToken cancellationToken = default)
        => Set.AsNoTracking()
            .Include(movie => movie.Genre)
            .Where(movie => movie.IsAvailable)
            .ToListAsync(cancellationToken);
}
