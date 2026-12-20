using tp2.Data;
using tp2.Repositories;

namespace tp2.Services;

public class RentalService(RentalRepository repository)
{
    public async Task<string?> RentAsync(int movieId, int customerId)
    {
        var result = await repository.TryCreateAsync(movieId, customerId);
        return result switch
        {
            RentalWriteResult.Success => null,
            RentalWriteResult.IncompatibleDatabases => "Les deux bases doivent être sur la même instance SQL Server pour enregistrer la location.",
            RentalWriteResult.MovieUnavailable => "Ce film n’est plus disponible.",
            RentalWriteResult.CustomerNotFound => "Sélectionnez un client valide.",
            _ => "La location n’a pas pu être enregistrée. Actualisez la fiche du film avant de réessayer."
        };
    }
}
