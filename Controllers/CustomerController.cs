using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TP1.Data;
using Microsoft.AspNetCore.Authorization;
using TP1.Models;

namespace TP1.Controllers;

[Authorize(Roles = "Admin")]
public class CustomerController : Controller
{
    private readonly RentalDbContext _db;
    private readonly ILogger<CustomerController> _logger;

    public CustomerController(RentalDbContext db, ILogger<CustomerController> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var customersWithMembership = _db.Customers
            .AsNoTracking()
            .Include(customer => customer.MembershipType)
            .OrderBy(customer => customer.Name);

        var customerSummary = _db.Customers
            .AsNoTracking()
            .OrderBy(customer => customer.Name)
            .Select(customer => new CustomerSummaryViewModel
            {
                Name = customer.Name,
                Email = customer.Email,
                MembershipName = customer.MembershipType!.Name,
                DiscountPercent = customer.MembershipType.DiscountPercent
            });

        _logger.LogInformation("Customer query using Include:{NewLine}{Sql}", Environment.NewLine, customersWithMembership.ToQueryString());
        _logger.LogInformation("Customer query using projection:{NewLine}{Sql}", Environment.NewLine, customerSummary.ToQueryString());

        return View(await customersWithMembership.ToListAsync());
    }

    [HttpGet]
    public IActionResult Create()
    {
        LoadMemberships();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Customer customer)
    {
        if (!ModelState.IsValid)
        {
            LoadMemberships();
            ViewBag.Errors = ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage)
                .ToList();
            return View(customer);
        }

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private void LoadMemberships()
    {
        ViewBag.Memberships = _db.MembershipTypes
            .AsNoTracking()
            .OrderBy(membership => membership.Name)
            .Select(membership => new SelectListItem
            {
                Text = membership.Name,
                Value = membership.Id.ToString()
            })
            .ToList();
    }
}

public class CustomerSummaryViewModel
{
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string MembershipName { get; set; } = string.Empty;
    public int DiscountPercent { get; set; }
}
