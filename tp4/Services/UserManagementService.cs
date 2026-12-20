using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using tp2.Models;
using tp2.ViewModels;

namespace tp2.Services;

public class UserManagementService(UserManager<ApplicationUser> userManager) : IUserManagementService
{
    public async Task<List<UserListItemVm>> GetUsersAsync()
    {
        var users = await userManager.Users.AsNoTracking()
            .OrderBy(user => user.Email)
            .ToListAsync();

        var result = new List<UserListItemVm>(users.Count);
        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            result.Add(new UserListItemVm(user.Id, user.Email ?? user.UserName ?? "", user.City, user.CustomerId, roles.ToList()));
        }
        return result;
    }
}
