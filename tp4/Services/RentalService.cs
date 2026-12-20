using Microsoft.EntityFrameworkCore;
using tp2.Models;
using tp2.Repositories;
using tp2.ViewModels;

namespace tp2.Services;

public class RentalService(
    IGenericRepository<Rental> rentals,
    IGenericRepository<Customer> customers,
    IMovieRepository movies,
    IUnitOfWork unitOfWork,
    ILogger<RentalService> logger) : IRentalService
{
    // II.5 — Louer : vérifier le film, le passer indisponible (CatalogDb) puis créer la location (RentalDb).
    public async Task<RentOutcome> RentAsync(int movieId, int customerId)
    {
        var movie = await movies.GetByIdAsync(movieId); // entité suivie
        if (movie is null)
            return RentOutcome.MovieNotFound;
        if (!movie.IsAvailable)
            return RentOutcome.MovieUnavailable;

        // 1) Le catalogue d'abord : c'est l'écriture qui sert de verrou (voir Q10).
        movie.IsAvailable = false;
        try
        {
            await unitOfWork.SaveCatalogChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Un autre client a modifié le film entre notre lecture et notre écriture.
            logger.LogWarning("Conflit de concurrence sur le film {MovieId}.", movieId);
            return RentOutcome.ConcurrencyConflict;
        }

        // 2) Puis la location. En cas d'échec : compensation (le film redevient disponible).
        try
        {
            await rentals.AddAsync(new Rental { MovieId = movieId, CustomerId = customerId, RentedAt = DateTime.UtcNow });
            await unitOfWork.SaveRentalChangesAsync();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Location non enregistrée, compensation sur le film {MovieId}.", movieId);
            movie.IsAvailable = true;
            await unitOfWork.SaveCatalogChangesAsync();
            throw;
        }

        return RentOutcome.Success;
    }

    // Q11 — contrôle de propriété côté service (correction de l'IDOR) : la location
    // n'est renvoyée que si elle appartient au client courant. Sinon null => 404,
    // ce qui ne révèle même pas l'existence de la location.
    public async Task<RentalDetailsVm?> GetRentalDetailsAsync(int rentalId, int currentCustomerId)
    {
        var rental = await rentals.Query().AsNoTracking()
            .Include(r => r.Customer)
            .SingleOrDefaultAsync(r => r.Id == rentalId && r.CustomerId == currentCustomerId);
        if (rental is null)
            return null;
        var title = await movies.Query().Where(m => m.Id == rental.MovieId).Select(m => m.Name).SingleOrDefaultAsync();
        return new RentalDetailsVm(rental.Id, rental.CustomerId, rental.Customer?.Name ?? "", rental.MovieId,
            title ?? "(film supprimé)", rental.RentedAt);
    }

    // I.6 — Rental (RentalDbContext) et Movie (CatalogDbContext) sont dans deux bases :
    // pas de JOIN SQL possible. Stratégie en DEUX requêtes (pas N+1) :
    //   1) les locations du client (RentalDb) ;
    //   2) UNE seule requête catalogue « WHERE Id IN (...) » pour tous les titres ;
    //   puis la jointure est faite en mémoire via un dictionnaire.
    public async Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
    {
        var customerRentals = await rentals.Query().AsNoTracking()
            .Where(rental => rental.CustomerId == customerId)
            .OrderByDescending(rental => rental.RentedAt)
            .Select(rental => new { rental.Id, rental.MovieId, rental.RentedAt })
            .ToListAsync();

        var movieIds = customerRentals.Select(rental => rental.MovieId).Distinct().ToList();
        var titles = await movies.Query().AsNoTracking()
            .Where(movie => movieIds.Contains(movie.Id))
            .Select(movie => new { movie.Id, movie.Name })
            .ToDictionaryAsync(movie => movie.Id, movie => movie.Name);

        return customerRentals
            .Select(rental => new RentalHistoryItemVm(rental.Id, rental.MovieId,
                titles.GetValueOrDefault(rental.MovieId, "(film supprimé)"), rental.RentedAt))
            .ToList();
    }

    /// <summary>Q4 : version naïve (join entre deux contextes) — lève une exception, gardée pour démonstration.</summary>
    public Task<List<RentalHistoryItemVm>> GetRentalHistoryWithCrossContextJoinAsync(int customerId)
        => rentals.Query()
            .Where(rental => rental.CustomerId == customerId)
            .Join(movies.Query(), rental => rental.MovieId, movie => movie.Id,
                (rental, movie) => new RentalHistoryItemVm(rental.Id, movie.Id, movie.Name, rental.RentedAt))
            .ToListAsync();

    // 9. Les n dernières locations d'un client.
    public Task<List<Rental>> GetLastRentalsAsync(int customerId, int n)
        => rentals.Query().AsNoTracking()
            .Where(rental => rental.CustomerId == customerId)
            .OrderByDescending(rental => rental.RentedAt)
            .Take(n)
            .ToListAsync();

    // 10. Films les plus loués : agrégation côté RentalDb (GROUP BY), puis les titres
    //     sont lus en UNE requête dans le catalogue (Contains => IN (...)).
    public async Task<List<MovieRentalCountVm>> GetMostRentedMoviesAsync(int top)
    {
        var counts = await rentals.Query()
            .GroupBy(rental => rental.MovieId)
            .Select(group => new { MovieId = group.Key, Count = group.Count() })
            .OrderByDescending(entry => entry.Count)
            .Take(top)
            .ToListAsync();

        var ids = counts.Select(entry => entry.MovieId).ToList();
        var titles = await movies.Query()
            .Where(movie => ids.Contains(movie.Id))
            .ToDictionaryAsync(movie => movie.Id, movie => movie.Name);

        return counts
            .Select(entry => new MovieRentalCountVm(entry.MovieId,
                titles.GetValueOrDefault(entry.MovieId, $"Film #{entry.MovieId} (supprimé)"), entry.Count))
            .ToList();
    }

    // 11. Films jamais loués : les MovieId loués viennent de RentalDb, le filtre
    //     « NOT IN » est appliqué dans CatalogDb (deux contextes => deux requêtes).
    public async Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync()
    {
        var rentedIds = await rentals.Query()
            .Select(rental => rental.MovieId)
            .Distinct()
            .ToListAsync();

        return await movies.Query().AsNoTracking()
            .Where(movie => !rentedIds.Contains(movie.Id))
            .OrderBy(movie => movie.Name)
            .Select(movie => new MovieListItemVm(movie.Name, movie.Genre!.Name, movie.IsAvailable))
            .ToListAsync();
    }

    // 12. Moyenne du nombre de locations par client (clients sans location inclus).
    public async Task<double> GetAverageRentalsPerCustomerAsync()
    {
        if (!await customers.Query().AnyAsync())
            return 0;
        return await customers.Query()
            .Select(customer => customer.Rentals.Count)
            .AverageAsync();
    }
}
