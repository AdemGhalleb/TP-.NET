using Microsoft.EntityFrameworkCore;
using TP1.Models;
using System.Text.Json;

namespace TP1.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Genre> Genres => Set<Genre>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Movie>()
            .HasOne(movie => movie.Genre)
            .WithMany(genre => genre.Movies)
            .HasForeignKey(movie => movie.GenreId)
            .OnDelete(DeleteBehavior.Restrict);

        var seedPath = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "genres.json");
        var genres = JsonSerializer.Deserialize<List<Genre>>(
            File.ReadAllText(seedPath),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException($"Could not load genre seed data from '{seedPath}'.");

        modelBuilder.Entity<Genre>().HasData(genres);
        modelBuilder.Entity<Movie>().HasData(
            new Movie { Id = 1001, Name = "Inception", GenreId = 4, IsAvailable = true },
            new Movie { Id = 1002, Name = "Gladiator", GenreId = 1, IsAvailable = true },
            new Movie { Id = 1003, Name = "Interstellar", GenreId = 4, IsAvailable = true });
    }
}