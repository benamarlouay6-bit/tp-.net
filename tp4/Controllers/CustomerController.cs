using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using tp2.Data;
using Microsoft.AspNetCore.Mvc.Rendering;
using tp2.Models;
using tp2.Services;

namespace tp2.Controllers;

[Authorize(Roles = IdentitySeeder.AdminRole)]
public class CustomerController(ICustomerService customerService) : Controller
{
    public async Task<IActionResult> Index() => View(await customerService.GetAllAsync());

    public async Task<IActionResult> Create()
    {
        await LoadMembershipsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer customer)
    {
        if (ModelState.IsValid && !await customerService.MembershipTypeExistsAsync(customer.MembershipTypeId))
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

        await customerService.CreateAsync(customer);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMembershipsAsync()
    {
        var types = await customerService.GetMembershipTypesAsync();
        ViewBag.Memberships = types
            .Select(type => new SelectListItem { Text = type.Name, Value = type.Id.ToString() })
            .ToList();
    }
}
