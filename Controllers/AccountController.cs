using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TP1.Data;
using TP1.Models;

namespace TP1.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly RentalDbContext _rentals;

    public AccountController(
        UserManager<ApplicationUser> users,
        SignInManager<ApplicationUser> signIn,
        RentalDbContext rentals)
    {
        _users = users;
        _signIn = signIn;
        _rentals = rentals;
    }

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(string email, string password, string city)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(city))
        {
            ModelState.AddModelError("", "E-mail, mot de passe et ville sont obligatoires.");
            return View();
        }

        var customer = new Customer
        {
            Name = email,
            Email = email,
            MembershipTypeId = 1
        };
        _rentals.Customers.Add(customer);
        try
        {
            await _rentals.SaveChangesAsync();
        }
        catch (Exception)
        {
            ModelState.AddModelError("", "Impossible de créer le client lié au compte.");
            return View();
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            City = city,
            CustomerId = customer.Id
        };
        var result = await _users.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            _rentals.Customers.Remove(customer);
            await _rentals.SaveChangesAsync();
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);
            return View();
        }

        await _users.AddToRoleAsync(user, "Customer");
        await _signIn.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Index", "Movies");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password, string? returnUrl)
    {
        var result = await _signIn.PasswordSignInAsync(email, password, isPersistent: false, lockoutOnFailure: false);
        if (result.Succeeded)
            return LocalRedirect(string.IsNullOrEmpty(returnUrl) ? "/" : returnUrl);

        ModelState.AddModelError("", "Connexion invalide.");
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}
