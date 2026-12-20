using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using tp2.Data;
using tp2.Services;

namespace tp2.Controllers;

[Authorize(Roles = IdentitySeeder.AdminRole)]
public class UserManagementController(IUserManagementService users) : Controller
{
    public async Task<IActionResult> Index() => View(await users.GetUsersAsync());
}
