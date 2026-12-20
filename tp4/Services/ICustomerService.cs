using tp2.Models;

namespace tp2.Services;

public interface ICustomerService
{
    Task<List<Customer>> GetAllAsync();
    Task<List<MembershipType>> GetMembershipTypesAsync();
    Task<bool> MembershipTypeExistsAsync(int id);
    Task CreateAsync(Customer customer);
}
