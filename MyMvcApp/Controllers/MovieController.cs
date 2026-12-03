using Microsoft.AspNetCore.Mvc;
using MyMvcApp.Models;

namespace MyMvcApp.Controllers;

public class MovieController : Controller
{
    private static readonly List<Movie> movies =
    [
        new Movie { Id = 1, Name = "Inception" },
        new Movie { Id = 2, Name = "The Matrix" },
        new Movie { Id = 3, Name = "Interstellar" },
        new Movie { Id = 4, Name = "Blade Runner 2049" }
    ];

    private static readonly List<Customer> customers =
    [
        new Customer { Id = 1, Name = "Amine" },
        new Customer { Id = 2, Name = "Sarra" }
    ];

    public IActionResult Index()
    {
        return View(movies);
    }

    public IActionResult Details(int id)
    {
        var movie = movies.Find(movie => movie.Id == id);
        return movie is null ? NotFound() : View(movie);
    }

    public IActionResult Edit(int id)
    {
        return Content("Test Id " + id);
    }

    public IActionResult Reservations()
    {
        var viewModel = new MovieCustomerViewModel
        {
            Movie = movies[0],
            Customers = customers
        };

        return View(viewModel);
    }

    public IActionResult CustomerDetails(int id)
    {
        var customer = customers.Find(customer => customer.Id == id);
        return Content(customer?.Name ?? "Client introuvable");
    }

    // Reached with the convention-based route: /Movie/released/2020/03
    public IActionResult ByRelease(int year, int? month)
    {
        return month.HasValue
            ? Content($"Movies released in {month:D2}/{year}")
            : Content($"Movies released in {year}");
    }

    // Attribute-routing version, kept on a distinct URL so it does not conflict
    // with the convention-based endpoint above.
    [HttpGet("Movie/released-attribute/{year:int:length(4)}/{month:int:range(1,12)?}")]
    public IActionResult ByReleaseAttribute(int year, int? month)
    {
        return ByRelease(year, month);
    }
}

    /*
question 4:
1. Lisibilité :
   Le routage conventionnel centralise les routes dans Program.cs,
   tandis que le routage par attributs définit les routes directement
   dans les contrôleurs et les actions.

2. Granularité :
   Le routage conventionnel suit une structure générale,
   tandis que le routage par attributs permet de personnaliser
   précisément chaque URL.

3. Utilisation :
   Le routage conventionnel est adapté aux applications MVC classiques,
   tandis que le routage par attributs est particulièrement adapté
   aux API REST.
*/
