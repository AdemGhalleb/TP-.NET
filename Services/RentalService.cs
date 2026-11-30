using Microsoft.EntityFrameworkCore;
using TP1.Data;

namespace TP1.Services;

public sealed record RentalResult(bool Succeeded, string? ErrorMessage = null);

public class RentalService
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
}
