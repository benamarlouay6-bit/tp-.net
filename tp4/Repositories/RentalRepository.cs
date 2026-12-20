using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using tp2.Data;

namespace tp2.Repositories;

public class RentalRepository(CatalogDbContext catalog, RentalDbContext rentals, ILogger<RentalRepository> logger)
{
    public async Task<RentalWriteResult> TryCreateAsync(int movieId, int customerId)
    {
        var catalogConnection = new SqlConnectionStringBuilder(catalog.Database.GetConnectionString());
        var rentalConnection = new SqlConnectionStringBuilder(rentals.Database.GetConnectionString());

        if (string.IsNullOrWhiteSpace(rentalConnection.InitialCatalog) ||
            !string.Equals(catalogConnection.DataSource, rentalConnection.DataSource, StringComparison.OrdinalIgnoreCase))
        {
            return RentalWriteResult.IncompatibleDatabases;
        }

        // A transaction on one SQL Server connection can write to both local databases.
        using var identifierBuilder = new SqlCommandBuilder();
        var rentalDatabase = identifierBuilder.QuoteIdentifier(rentalConnection.InitialCatalog);
        try
        {
            await using var transaction = await catalog.Database.BeginTransactionAsync();
            var updated = await catalog.Movies
                .Where(movie => movie.Id == movieId && movie.IsAvailable)
                .ExecuteUpdateAsync(setters => setters.SetProperty(movie => movie.IsAvailable, false));
            if (updated == 0)
                return RentalWriteResult.MovieUnavailable;

            var sql = $"""
                INSERT INTO {rentalDatabase}.[rental].[Rentals] ([MovieId], [CustomerId], [RentedAt])
                SELECT @movieId, [Id], SYSUTCDATETIME()
                FROM {rentalDatabase}.[rental].[Customers]
                WHERE [Id] = @customerId;
                """;
            var inserted = await catalog.Database.ExecuteSqlRawAsync(sql,
                new SqlParameter("@movieId", movieId), new SqlParameter("@customerId", customerId));
            if (inserted == 0)
                return RentalWriteResult.CustomerNotFound;

            await transaction.CommitAsync();
            return RentalWriteResult.Success;
        }
        catch (SqlException exception)
        {
            logger.LogError(exception, "Échec de la location du film {MovieId}.", movieId);
            return RentalWriteResult.WriteFailed;
        }
    }
}

public enum RentalWriteResult
{
    Success,
    IncompatibleDatabases,
    MovieUnavailable,
    CustomerNotFound,
    WriteFailed
}
