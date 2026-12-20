using tp2.Models;

namespace tp2.Services;

public interface IGenreService
{
    Task<List<Genre>> GetAllAsync();
    Task CreateAsync(Genre genre);
}
