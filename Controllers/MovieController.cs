
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TP1.Models;
using TP1.Data;
using TP1.Services;
using Microsoft.AspNetCore.Authorization;

namespace TP1.Controllers
{
    public class MoviesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly RentalDbContext _rentalContext;
        private readonly ReviewService _reviewService;
        private readonly RentalService _rentalService;

        public MoviesController(
            ApplicationDbContext context,
            RentalDbContext rentalContext,
            ReviewService reviewService,
            RentalService rentalService)
        {
            _context = context;
            _rentalContext = rentalContext;
            _reviewService = reviewService;
            _rentalService = rentalService;
        }

        // GET: /Movies
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var movies = await _context.Movies
                .Include(m => m.Genre)
                .ToListAsync();

            return View(movies);
        }

        // GET: /Movies/Details/5
        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var movie = await _context.Movies
                .Include(m => m.Genre)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null)
            {
                return NotFound();
            }

            var reviews = await _reviewService.GetByMovieIdAsync(movie.Id);
            var customers = await _rentalContext.Customers
                .AsNoTracking()
                .OrderBy(customer => customer.Name)
                .Select(customer => new SelectListItem(customer.Name, customer.Id.ToString()))
                .ToListAsync();

            return View(new MovieDetailsViewModel
            {
                Movie = movie,
                Reviews = reviews,
                Customers = customers
            });
        }

        // GET: /Movies/Create
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Genres = new SelectList(
                await _context.Genres.ToListAsync(),
                "Id",
                "Name");

            return View();
        }

        // POST: /Movies/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Movie movie)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Genres = new SelectList(
                    await _context.Genres.ToListAsync(),
                    "Id",
                    "Name",
                    movie.GenreId);

                return View(movie);
            }

            movie.IsAvailable = true;
            _context.Movies.Add(movie);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Rent(int movieId, int customerId)
        {
            var result = await _rentalService.RentAsync(movieId, customerId);
            if (!result.Succeeded)
            {
                TempData["Error"] = result.ErrorMessage;
            }
            else
            {
                TempData["Success"] = "Le film a été loué avec succès.";
            }

            return RedirectToAction(nameof(Details), new { id = movieId });
        }
    }
}
