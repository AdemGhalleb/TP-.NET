using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TP1.Models;
using TP1.Services;

namespace TP1.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly IRentalService _rentals;
    private readonly UserManager<ApplicationUser> _users;

    public RentalController(IRentalService rentals, UserManager<ApplicationUser> users)
    {
        _rentals = rentals;
        _users = users;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        var user = await _users.GetUserAsync(User);
        if (user?.CustomerId is not int customerId)
            return Forbid();

        var result = await _rentals.RentAsync(movieId, customerId);
        if (!result.Succeeded)
            TempData["Error"] = result.ErrorMessage;
        else
            TempData["Success"] = "Le film a été loué avec succès.";

        return RedirectToAction(nameof(MesLocations));
    }

    public async Task<IActionResult> MesLocations()
    {
        var user = await _users.GetUserAsync(User);
        if (user?.CustomerId is not int customerId)
            return Forbid();

        return View(await _rentals.GetRentalHistoryAsync(customerId));
    }

    public async Task<IActionResult> Details(int id)
    {
        var user = await _users.GetUserAsync(User);
        if (user?.CustomerId is not int customerId)
            return Forbid();

        var rental = await _rentals.GetRentalDetailsAsync(id, customerId);
        if (rental == null)
            return NotFound();

        return View(rental);
    }
}
