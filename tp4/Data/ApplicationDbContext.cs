using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using tp2.Models;

namespace tp2.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Genre> Genres => Set<Genre>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "genres.json");
        var genres = JsonSerializer.Deserialize<List<Genre>>(File.ReadAllText(path))
            ?? throw new InvalidOperationException("Le fichier des genres ne contient aucune liste.");
        modelBuilder.Entity<Genre>().HasData(genres);

        var actionId = genres.Single(genre => genre.Name == "Action").Id;
        var scienceFictionId = genres.Single(genre => genre.Name == "Science-fiction").Id;
        modelBuilder.Entity<Movie>().HasData(
            new Movie { Id = 1, Name = "Inception", GenreId = scienceFictionId },
            new Movie { Id = 2, Name = "Gladiator", GenreId = actionId },
            new Movie { Id = 3, Name = "Interstellar", GenreId = scienceFictionId });
    }
}
