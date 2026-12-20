using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using tp2.Data;

namespace tp2.Repositories;

/// <summary>
/// Implémentation EF Core du repository générique.
/// La solution possède deux DbContext : le conteneur DI ne sait pas quel DbContext
/// injecter pour un paramètre de type « DbContext » (Q1). On reçoit donc les deux
/// contextes concrets et on choisit celui dont le modèle contient l'entité T.
/// </summary>
public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly DbContext Context;
    protected readonly DbSet<T> Set;

    public GenericRepository(CatalogDbContext catalog, RentalDbContext rental)
    {
        Context = ResolveContext(catalog, rental);
        Set = Context.Set<T>();
    }

    private static DbContext ResolveContext(params DbContext[] contexts)
        => contexts.FirstOrDefault(context => context.Model.FindEntityType(typeof(T)) is not null)
           ?? throw new InvalidOperationException(
               $"Aucun DbContext ne déclare l'entité {typeof(T).Name}.");

    public Task<List<T>> GetAllAsync(CancellationToken cancellationToken = default)
        => Set.AsNoTracking().ToListAsync(cancellationToken);

    public async Task<T?> GetByIdAsync(object id, CancellationToken cancellationToken = default)
        => await Set.FindAsync([id], cancellationToken);

    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        => Set.AsNoTracking().Where(predicate).ToListAsync(cancellationToken);

    public async Task AddAsync(T entity, CancellationToken cancellationToken = default)
        => await Set.AddAsync(entity, cancellationToken);

    public void Update(T entity) => Set.Update(entity);

    public void Remove(T entity) => Set.Remove(entity);

    public IQueryable<T> Query() => Set.AsQueryable();
}
