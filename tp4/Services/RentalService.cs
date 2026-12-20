using Microsoft.EntityFrameworkCore;
using tp2.Models;
using tp2.Repositories;
using tp2.ViewModels;

namespace tp2.Services;

public class RentalService(
    RentalRepository rentalWriter,
    IGenericRepository<Rental> rentals,
    IGenericRepository<Customer> customers,
    IMovieRepository movies) : IRentalService
{
    public async Task<string?> RentAsync(int movieId, int customerId)
    {
        var result = await rentalWriter.TryCreateAsync(movieId, customerId);
        return result switch
        {
            RentalWriteResult.Success => null,
            RentalWriteResult.IncompatibleDatabases => "Les deux bases doivent être sur la même instance SQL Server pour enregistrer la location.",
            RentalWriteResult.MovieUnavailable => "Ce film n’est plus disponible.",
            RentalWriteResult.CustomerNotFound => "Sélectionnez un client valide.",
            _ => "La location n’a pas pu être enregistrée. Actualisez la fiche du film avant de réessayer."
        };
    }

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
