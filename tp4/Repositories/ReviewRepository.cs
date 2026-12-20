using MongoDB.Driver;
using tp2.Models;

namespace tp2.Repositories;

public class ReviewRepository(IMongoCollection<MovieReview> reviews) : IReviewRepository
{
    public async Task<List<MovieReview>> GetByMovieAsync(int movieId, CancellationToken cancellationToken)
        => await reviews.Find(review => review.MovieId == movieId)
            .SortByDescending(review => review.Id)
            .ToListAsync(cancellationToken);

    public Task AddAsync(MovieReview review, CancellationToken cancellationToken)
        => reviews.InsertOneAsync(review, cancellationToken: cancellationToken);
}
