namespace tp2.ViewModels;

public record RentalDetailsVm(int RentalId, int CustomerId, string CustomerName, int MovieId, string MovieTitle, DateTime RentedAt);

public enum RentOutcome { Success, MovieNotFound, MovieUnavailable, ConcurrencyConflict }
