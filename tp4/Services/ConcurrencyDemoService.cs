using Microsoft.EntityFrameworkCore;
using tp2.Repositories;

namespace tp2.Services;

/// <summary>
/// Q10 : rejoue de façon déterministe deux clics « Louer » simultanés.
/// Deux scopes = deux requêtes HTTP = deux DbContext distincts.
/// </summary>
public class ConcurrencyDemoService(IServiceScopeFactory scopes)
{
    public async Task<List<string>> RunAsync(int movieId)
    {
        var log = new List<string>();
        using var scopeA = scopes.CreateScope();
        using var scopeB = scopes.CreateScope();
        var moviesA = scopeA.ServiceProvider.GetRequiredService<IMovieRepository>();
        var moviesB = scopeB.ServiceProvider.GetRequiredService<IMovieRepository>();
        var uowA = scopeA.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var uowB = scopeB.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var movieA = await moviesA.GetByIdAsync(movieId) ?? throw new InvalidOperationException("Film inconnu");
        var movieB = await moviesB.GetByIdAsync(movieId) ?? throw new InvalidOperationException("Film inconnu");
        log.Add($"t1 Client A lit le film : IsAvailable = {movieA.IsAvailable}");
        log.Add($"t2 Client B lit le film : IsAvailable = {movieB.IsAvailable}");

        movieA.IsAvailable = false;
        await uowA.SaveCatalogChangesAsync();
        log.Add("t3 Client A enregistre IsAvailable = false : OK (location A créée)");

        movieB.IsAvailable = false;
        try
        {
            await uowB.SaveCatalogChangesAsync();
            log.Add("t4 Client B enregistre IsAvailable = false : OK (location B créée) => FILM LOUÉ DEUX FOIS");
        }
        catch (DbUpdateConcurrencyException exception)
        {
            log.Add($"t4 Client B : {exception.GetType().Name} => location B refusée");
        }

        // Remise en état pour pouvoir rejouer la démonstration.
        using var reset = scopes.CreateScope();
        var movies = reset.ServiceProvider.GetRequiredService<IMovieRepository>();
        var movie = await movies.GetByIdAsync(movieId);
        movie!.IsAvailable = true;
        await reset.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveCatalogChangesAsync();
        return log;
    }
}
