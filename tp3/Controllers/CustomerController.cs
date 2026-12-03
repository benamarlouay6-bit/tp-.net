using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using tp2.Data;
using tp2.Models;

namespace tp2.Controllers;

public class CustomerController(RentalDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var customers = await db.Customers.AsNoTracking()
            .Include(customer => customer.MembershipType)
            .OrderBy(customer => customer.Name)
            .ToListAsync();
        return View(customers);
    }

    public async Task<IActionResult> Create()
    {
        await LoadMembershipsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer customer)
    {
        if (ModelState.IsValid && !await db.MembershipTypes.AnyAsync(type => type.Id == customer.MembershipTypeId))
        {
            ModelState.AddModelError(nameof(Customer.MembershipTypeId), "Sélectionnez un type d’abonnement valide.");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage)
                .ToList();
            await LoadMembershipsAsync();
            return View(customer);
        }

        db.Customers.Add(customer);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMembershipsAsync()
    {
        ViewBag.Memberships = await db.MembershipTypes.AsNoTracking()
            .OrderBy(type => type.Name)
            .Select(type => new SelectListItem { Text = type.Name, Value = type.Id.ToString() })
            .ToListAsync();
    }
}
