namespace MyMvcApp.Models;

public class MovieCustomerViewModel
{
    public required Movie Movie { get; set; }
    public List<Customer> Customers { get; set; } = [];
}
