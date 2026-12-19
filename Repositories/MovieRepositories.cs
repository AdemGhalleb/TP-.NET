using Microsoft.EntityFrameworkCore;
using TP1.Data;
using TP1.Models;

namespace TP1.Repositories;

public interface IMovieRepository : IGenericRepository<Movie, ApplicationDbContext>
{
    Task<List<Movie>> GetByGenreAsync(int genreId);
    Task<List<Movie>> GetAvailableAsync();
}

public class MovieRepository : GenericRepository<Movie, ApplicationDbContext>, IMovieRepository
{
    public MovieRepository(ApplicationDbContext context) : base(context) { }

    public Task<List<Movie>> GetByGenreAsync(int genreId) =>
        Context.Movies.Include(movie => movie.Genre)
            .Where(movie => movie.GenreId == genreId)
            .AsNoTracking().ToListAsync();

    public Task<List<Movie>> GetAvailableAsync() =>
        Context.Movies.Include(movie => movie.Genre)
            .Where(movie => movie.IsAvailable)
            .AsNoTracking().ToListAsync();
}
