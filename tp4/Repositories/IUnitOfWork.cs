namespace tp2.Repositories;

/// <summary>
/// Unité de travail (Q2) : c'est elle, appelée par la couche Service à la fin d'un cas
/// d'utilisation, qui valide les changements suivis par les DbContext.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveCatalogChangesAsync(CancellationToken cancellationToken = default);
    Task<int> SaveRentalChangesAsync(CancellationToken cancellationToken = default);
}
