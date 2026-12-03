namespace tp2.Models;

public class Rental
{
    public int Id { get; set; }
    public int MovieId { get; set; } // Référence logique vers le catalogue.
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateTime RentedAt { get; set; }
}
