using Microsoft.EntityFrameworkCore;
using tp2.Models;
using tp2.Repositories;

namespace tp2.Services;

public class CustomerService(
    IGenericRepository<Customer> customers,
    IGenericRepository<MembershipType> membershipTypes,
    IUnitOfWork unitOfWork) : ICustomerService
{
    public Task<List<Customer>> GetAllAsync()
        => customers.Query().AsNoTracking()
            .Include(customer => customer.MembershipType)
            .OrderBy(customer => customer.Name)
            .ToListAsync();

    public Task<List<MembershipType>> GetMembershipTypesAsync()
        => membershipTypes.Query().AsNoTracking().OrderBy(type => type.Name).ToListAsync();

    public Task<bool> MembershipTypeExistsAsync(int id)
        => membershipTypes.Query().AnyAsync(type => type.Id == id);

    public async Task CreateAsync(Customer customer)
    {
        await customers.AddAsync(customer);
        await unitOfWork.SaveRentalChangesAsync();
    }
}
