using tp2.Data;

namespace tp2.Repositories;

public class UnitOfWork(CatalogDbContext catalog, RentalDbContext rental) : IUnitOfWork
{
    public Task<int> SaveCatalogChangesAsync(CancellationToken cancellationToken = default)
        => catalog.SaveChangesAsync(cancellationToken);

    public Task<int> SaveRentalChangesAsync(CancellationToken cancellationToken = default)
        => rental.SaveChangesAsync(cancellationToken);
}
