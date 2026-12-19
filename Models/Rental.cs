namespace TP1.Models;

public class Rental
{
    public int Id { get; set; }

    // Logical reference to a movie stored in the separate catalog database.
    public int MovieId { get; set; }

    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public DateTime RentedAt { get; set; } = DateTime.UtcNow;
}