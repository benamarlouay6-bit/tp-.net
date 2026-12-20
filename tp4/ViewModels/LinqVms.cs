namespace tp2.ViewModels;

// Projections (Select) : on n'expose jamais l'entité EF à la vue.
public record MovieListItemVm(string Name, string GenreName, bool IsAvailable);
public record GenreCountVm(int GenreId, string GenreName, int MovieCount);
public record MovieRentalCountVm(int MovieId, string Title, int RentalCount);
public record RentalHistoryItemVm(int RentalId, int MovieId, string MovieTitle, DateTime RentedAt);
public record SqlComparisonVm(string DeferredSql, string PrematureToListSql);
