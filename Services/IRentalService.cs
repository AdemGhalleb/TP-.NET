using TP1.Models;

namespace TP1.Services;

public interface IRentalService
{
    Task<RentalResult> RentAsync(int movieId, int customerId);
    Task<List<RentalHistoryItem>> GetRentalHistoryAsync(int customerId);
    Task<List<Rental>> GetLastRentalsAsync(int customerId, int n);
    Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top);
    Task<List<Movie>> GetNeverRentedMoviesAsync();
    Task<double> GetAverageRentalsPerCustomerAsync();
    Task<Rental?> GetRentalDetailsAsync(int rentalId, int customerId);
}

public sealed record RentalHistoryItem(string MovieTitle, DateTime RentedAt);
public sealed record MostRentedMovieVm(int MovieId, string Title, int Count);
