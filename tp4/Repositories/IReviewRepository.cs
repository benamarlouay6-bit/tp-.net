using tp2.Models;

namespace tp2.Repositories;

/// <summary>
/// Avis stockés dans MongoDB (TP3). N'hérite PAS de IGenericRepository&lt;T&gt; (Q3) :
/// ce contrat est pensé pour EF Core (IQueryable traduit en SQL, Update/Remove sur un
/// change tracker, SaveChanges différé, clé int) alors que le driver MongoDB écrit
/// immédiatement, identifie les documents par ObjectId et n'a pas de change tracker.
/// </summary>
public interface IReviewRepository
{
    Task<List<MovieReview>> GetByMovieAsync(int movieId, CancellationToken cancellationToken);
    Task AddAsync(MovieReview review, CancellationToken cancellationToken);
}
