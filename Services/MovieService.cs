using Microsoft.EntityFrameworkCore;
using TP1.Data;
using TP1.Models;
using TP1.Repositories;

namespace TP1.Services;

public interface IMovieService
{
    Task<List<Movie>> GetByGenreAsync(int genreId);
    Task<List<Movie>> GetOrderedAsync();
    Task<List<Movie>> GetAvailableByGenreAsync(int genreId, int skip, int take);
    Task<List<MovieListItemVm>> GetMovieListAsync();
    Task<List<GenreCountVm>> GetMovieCountByGenreAsync();
    Task<List<Movie>> SearchAsync(string? keyword, int? genreId, bool onlyAvailable);
    Task<bool> CanDeleteGenreAsync(int genreId);
}

public sealed record GenreCountVm(string GenreName, int Count);

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movies;
    private readonly ApplicationDbContext _catalog;

    public MovieService(IMovieRepository movies, ApplicationDbContext catalog)
    {
        _movies = movies;
        _catalog = catalog;
    }

    public Task<List<Movie>> GetByGenreAsync(int genreId) => _movies.GetByGenreAsync(genreId);

    public async Task<List<Movie>> GetOrderedAsync() =>
        await _catalog.Movies.Include(movie => movie.Genre)
            .OrderBy(movie => movie.Name)
            .ThenBy(movie => movie.Genre!.Name)
            .AsNoTracking()
            .ToListAsync();

    public async Task<List<Movie>> GetAvailableByGenreAsync(int genreId, int skip, int take) =>
        await _catalog.Movies.Include(movie => movie.Genre)
            .Where(movie => movie.IsAvailable && movie.GenreId == genreId)
            .OrderBy(movie => movie.Name)
            .ThenBy(movie => movie.Genre!.Name)
            .Skip(skip).Take(take)
            .AsNoTracking()
            .ToListAsync();

    public Task<List<MovieListItemVm>> GetMovieListAsync() =>
        _catalog.Movies
            .Select(movie => new MovieListItemVm
            {
                Id = movie.Id,
                Name = movie.Name,
                GenreName = movie.Genre!.Name,
                IsAvailable = movie.IsAvailable
            })
            .AsNoTracking().ToListAsync();

    public async Task<List<GenreCountVm>> GetMovieCountByGenreAsync() =>
        await _catalog.Genres
            .GroupJoin(_catalog.Movies, genre => genre.Id, movie => movie.GenreId,
                (genre, movies) => new GenreCountVm(genre.Name, movies.Count()))
            .OrderByDescending(item => item.Count)
            .AsNoTracking()
            .ToListAsync();

    public async Task<List<Movie>> SearchAsync(string? keyword, int? genreId, bool onlyAvailable)
    {
        IQueryable<Movie> query = _catalog.Movies.Include(movie => movie.Genre);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var lowered = keyword.Trim().ToLower();
            query = query.Where(movie => movie.Name.ToLower().Contains(lowered));
        }
        if (genreId.HasValue)
            query = query.Where(movie => movie.GenreId == genreId.Value);
        if (onlyAvailable)
            query = query.Where(movie => movie.IsAvailable);

        return await query.OrderBy(movie => movie.Name).AsNoTracking().ToListAsync();
    }

    public Task<bool> CanDeleteGenreAsync(int genreId) =>
        _catalog.Movies.AllAsync(movie => movie.GenreId != genreId);
}
