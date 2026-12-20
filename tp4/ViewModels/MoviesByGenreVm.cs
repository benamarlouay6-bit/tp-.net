using Microsoft.AspNetCore.Mvc.Rendering;
using tp2.Models;

namespace tp2.ViewModels;

public class MoviesByGenreVm
{
    public int? GenreId { get; init; }
    public bool OnlyAvailable { get; init; }
    public string SortOrder { get; init; } = "name";
    public required SelectList Genres { get; init; }
    public required PagedResult<Movie> Movies { get; init; }
}
