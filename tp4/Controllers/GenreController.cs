using Microsoft.AspNetCore.Mvc;
using tp2.Models;
using tp2.Services;

namespace tp2.Controllers;

public class GenreController(IGenreService genreService) : Controller
{
    public async Task<IActionResult> Index() => View(await genreService.GetAllAsync());

    public IActionResult Create() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid)
            return View(genre);

        await genreService.CreateAsync(genre);
        return RedirectToAction(nameof(Index));
    }
}
