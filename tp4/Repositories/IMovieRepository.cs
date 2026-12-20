using tp2.Models;

namespace tp2.Repositories;

public interface IMovieRepository : IGenericRepository<Movie>
{
    /// <remarks>Les identifiants du projet sont des int (TP2/TP3), d'où int au lieu de Guid.</remarks>
    Task<List<Movie>> GetByGenreAsync(int genreId, CancellationToken cancellationToken = default);

    /// <summary>Films disponibles, avec leur Genre chargé en eager loading.</summary>
    Task<List<Movie>> GetAvailableAsync(CancellationToken cancellationToken = default);
}
