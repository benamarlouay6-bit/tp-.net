using System.ComponentModel.DataAnnotations;
using tp2.Models;

namespace tp2.ViewModels;

public class MovieDetailsViewModel
{
    public required Movie Movie { get; init; }
    public IReadOnlyList<MovieReview> Reviews { get; init; } = [];
    public double? AverageRating { get; init; }
    public bool ReviewsUnavailable { get; init; }
    public MovieReviewInput Review { get; init; } = new();
}

public class MovieReviewInput
{
    [Required(ErrorMessage = "Saisissez une note.")]
    [Range(1, 5, ErrorMessage = "La note doit être comprise entre 1 et 5.")]
    public int? Rating { get; set; }

    [StringLength(2000)]
    public string? Comment { get; set; }

    [StringLength(200)]
    public string? Tags { get; set; }

    public bool Spoiler { get; set; }

    [StringLength(30)]
    public string? Language { get; set; }
}
