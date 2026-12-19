using Microsoft.EntityFrameworkCore;
using TP1.Data;
using TP1.Models;

namespace TP1.Services;

public sealed record RentalResult(bool Succeeded, string? ErrorMessage = null);

public class RentalService : IRentalService
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rentals;
    private readonly ILogger<RentalService> _logger;

    public RentalService(
        ApplicationDbContext catalog,
        RentalDbContext rentals,
        ILogger<RentalService> logger)
    {
        _catalog = catalog;
        _rentals = rentals;
        _logger = logger;
    }

    public async Task<RentalResult> RentAsync(int movieId, int customerId)
    {
        var movie = await _catalog.Movies.FirstOrDefaultAsync(item => item.Id == movieId);
        if (movie == null)
        {
            return new RentalResult(false, "Le film demandé est introuvable.");
        }

        if (!movie.IsAvailable)
        {
            return new RentalResult(false, "Ce film n'est plus disponible.");
        }

        if (!await _rentals.Customers.AnyAsync(customer => customer.Id == customerId))
        {
            return new RentalResult(false, "Le client sélectionné est introuvable.");
        }

        movie.IsAvailable = false;
        try
        {
            await _catalog.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException exception)
        {
            _logger.LogInformation(exception, "Movie {MovieId} was rented concurrently.", movieId);
            return new RentalResult(false, "Ce film vient d'être loué par un autre utilisateur.");
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Could not mark movie {MovieId} as unavailable.", movieId);
            return new RentalResult(false, "La disponibilité du film n'a pas pu être mise à jour.");
        }

        _rentals.Rentals.Add(new Rental
        {
            MovieId = movieId,
            CustomerId = customerId,
            RentedAt = DateTime.UtcNow
        });

        try
        {
            await _rentals.SaveChangesAsync();
            return new RentalResult(true);
        }
        catch (DbUpdateException rentalException)
        {
            _logger.LogError(rentalException, "Could not create rental for movie {MovieId}.", movieId);
            movie.IsAvailable = true;

            try
            {
                await _catalog.SaveChangesAsync();
            }
            catch (DbUpdateException compensationException)
            {
                _logger.LogError(
                    compensationException,
                    "Could not restore availability for movie {MovieId} after rental failure.",
                    movieId);
                return new RentalResult(
                    false,
                    "La location a échoué et la disponibilité du film n'a pas pu être rétablie. Contactez un administrateur.");
            }

            return new RentalResult(false, "La location n'a pas pu être enregistrée; le film est de nouveau disponible.");
        }
    }

    public async Task<List<RentalHistoryItem>> GetRentalHistoryAsync(int customerId)
    {
        var rentals = await _rentals.Rentals
            .AsNoTracking()
            .Where(rental => rental.CustomerId == customerId)
            .OrderByDescending(rental => rental.RentedAt)
            .ToListAsync();

        var movieIds = rentals.Select(rental => rental.MovieId).Distinct().ToList();
        var movies = await _catalog.Movies
            .AsNoTracking()
            .Where(movie => movieIds.Contains(movie.Id))
            .Select(movie => new { movie.Id, movie.Name })
            .ToDictionaryAsync(movie => movie.Id, movie => movie.Name);

        return rentals.Select(rental => new RentalHistoryItem(
            movies.TryGetValue(rental.MovieId, out var title) ? title : "Film supprimé",
            rental.RentedAt)).ToList();
    }

    public async Task<List<Rental>> GetLastRentalsAsync(int customerId, int n) =>
        await _rentals.Rentals
            .AsNoTracking()
            .Where(rental => rental.CustomerId == customerId)
            .OrderByDescending(rental => rental.RentedAt)
            .Take(n)
            .ToListAsync();

    public async Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top)
    {
        var counts = await _rentals.Rentals
            .AsNoTracking()
            .GroupBy(rental => rental.MovieId)
            .Select(group => new { MovieId = group.Key, Count = group.Count() })
            .OrderByDescending(item => item.Count)
            .Take(top)
            .ToListAsync();

        var ids = counts.Select(item => item.MovieId).ToList();
        var names = await _catalog.Movies
            .AsNoTracking()
            .Where(movie => ids.Contains(movie.Id))
            .Select(movie => new { movie.Id, movie.Name })
            .ToDictionaryAsync(movie => movie.Id, movie => movie.Name);

        return counts.Select(item => new MostRentedMovieVm(
            item.MovieId,
            names.GetValueOrDefault(item.MovieId, "Film supprimé"),
            item.Count)).ToList();
    }

    public async Task<List<Movie>> GetNeverRentedMoviesAsync()
    {
        var rentedIds = await _rentals.Rentals
            .AsNoTracking()
            .Select(rental => rental.MovieId)
            .Distinct()
            .ToListAsync();

        return await _catalog.Movies
            .AsNoTracking()
            .Where(movie => !rentedIds.Contains(movie.Id))
            .ToListAsync();
    }

    public async Task<double> GetAverageRentalsPerCustomerAsync()
    {
        var customerCount = await _rentals.Customers.CountAsync();
        if (customerCount == 0)
            return 0;
        var rentalCount = await _rentals.Rentals.CountAsync();
        return (double)rentalCount / customerCount;
    }

    public Task<Rental?> GetRentalDetailsAsync(int rentalId, int customerId) =>
        _rentals.Rentals
            .AsNoTracking()
            .FirstOrDefaultAsync(rental => rental.Id == rentalId && rental.CustomerId == customerId);
}
