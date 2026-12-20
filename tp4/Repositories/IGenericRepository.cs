using System.Linq.Expressions;

namespace tp2.Repositories;

/// <summary>
/// Accès aux données générique pour une entité EF Core.
/// Le repository n'appelle jamais SaveChangesAsync : c'est le rôle de l'unité de travail (IUnitOfWork).
/// </summary>
public interface IGenericRepository<T> where T : class
{
    Task<List<T>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default);
    Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);
    Task AddAsync(T entity, CancellationToken cancellationToken = default);
    void Update(T entity);
    void Remove(T entity);

    /// <summary>Requête composable (exécution différée) pour la couche Service.</summary>
    IQueryable<T> Query();
}
