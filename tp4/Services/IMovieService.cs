using tp2.Models;
using tp2.ViewModels;

namespace tp2.Services;

public interface IMovieService
{
    // I.4 — LINQ en syntaxe méthode
    Task<List<Movie>> GetByGenreAsync(int genreId);                       // 1. genre choisi par l'utilisateur
    Task<List<Movie>> GetAllOrderedByNameThenGenreAsync();                // 2. OrderBy(Name).ThenBy(Genre)
    Task<List<Movie>> GetByGenreIdAsync(int genreId);                     // 3. par GenreId (repository spécifique)
    Task<PagedResult<Movie>> GetAvailableByGenrePagedAsync(int genreId, string sortOrder, int page, int pageSize); // 4.

    // Catalogue (CRUD utilisé par MovieController)
    Task<PagedResult<Movie>> GetPagedAsync(string sortOrder, int page, int pageSize);
    Task<Movie?> GetDetailsAsync(int id);
    Task<bool> ExistsAsync(int id);
    Task<List<Genre>> GetGenresAsync();
    Task<bool> GenreExistsAsync(int genreId);
    Task CreateAsync(Movie movie);
    Task<bool> UpdateAsync(int id, string name, int genreId);
    Task DeleteAsync(int id);
}
