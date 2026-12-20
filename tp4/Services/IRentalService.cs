using tp2.Models;
using tp2.ViewModels;

namespace tp2.Services;

public interface IRentalService
{
    // II.5 — louer un film
    Task<RentOutcome> RentAsync(int movieId, int customerId);
    Task<RentalDetailsVm?> GetRentalDetailsAsync(int rentalId, int currentCustomerId);

    // I.6 — service qui traverse deux contextes
    Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);

    // I.5 — requêtes LINQ avancées
    Task<List<Rental>> GetLastRentalsAsync(int customerId, int n);           // 9. OrderByDescending, Take
    Task<List<MovieRentalCountVm>> GetMostRentedMoviesAsync(int top);        // 10. GroupBy, agrégation, Take
    Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync();                 // 11. Contains, deux contextes
    Task<double> GetAverageRentalsPerCustomerAsync();                        // 12. Average, Count
}
