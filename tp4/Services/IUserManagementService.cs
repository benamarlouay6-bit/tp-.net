using tp2.ViewModels;

namespace tp2.Services;

public interface IUserManagementService
{
    Task<List<UserListItemVm>> GetUsersAsync();
}
