using Microsoft.AspNetCore.Identity;

namespace TP1.Models;

public class ApplicationUser : IdentityUser
{
    public string City { get; set; } = string.Empty;

    // Logical link across databases: there is deliberately no foreign key to RentalDbContext.
    public int? CustomerId { get; set; }
}
