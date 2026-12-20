using Microsoft.EntityFrameworkCore;
using tp2.Models;
using tp2.Repositories;

namespace tp2.Services;

public class GenreService(IGenericRepository<Genre> genres, IUnitOfWork unitOfWork) : IGenreService
{
    public Task<List<Genre>> GetAllAsync()
        => genres.Query().AsNoTracking().OrderBy(genre => genre.Name).ToListAsync();

    public async Task CreateAsync(Genre genre)
    {
        await genres.AddAsync(genre);
        await unitOfWork.SaveCatalogChangesAsync();
    }
}
