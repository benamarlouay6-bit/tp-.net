using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using tp2.Models;
using tp2.Repositories;

namespace tp2.Services;

public class CustomerAccountService(
    IGenericRepository<Customer> customers,
    IUnitOfWork unitOfWork,
    UserManager<ApplicationUser> userManager,
    ILogger<CustomerAccountService> logger) : ICustomerAccountService
{
    private const int StandardMembershipId = 1;

    public async Task<int> EnsureCustomerAsync(ApplicationUser user, string? displayName = null)
    {
        // 1. Le lien existe déjà et le Customer est bien présent : rien à faire.
        if (user.CustomerId is int existingId
            && await customers.Query().AnyAsync(customer => customer.Id == existingId))
            return existingId;

        // 2. Idempotence : un Customer a pu être créé lors d'une tentative précédente
        //    dont la mise à jour de l'utilisateur a échoué -> on le réutilise.
        var customer = await customers.Query()
            .Where(c => c.Email == user.Email)
            .OrderBy(c => c.Id)
            .FirstOrDefaultAsync();

        if (customer is null)
        {
            customer = new Customer
            {
                Name = string.IsNullOrWhiteSpace(displayName) ? user.Email ?? user.UserName ?? "Client" : displayName.Trim(),
                Email = user.Email,
                MembershipTypeId = StandardMembershipId
            };
            await customers.AddAsync(customer);
            await unitOfWork.SaveRentalChangesAsync();
            logger.LogInformation("Customer {CustomerId} créé pour l'utilisateur {UserId}.", customer.Id, user.Id);
        }

        user.CustomerId = customer.Id;
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
            throw new InvalidOperationException("Impossible de lier le client au compte : "
                + string.Join(", ", result.Errors.Select(error => error.Description)));

        return customer.Id;
    }
}
