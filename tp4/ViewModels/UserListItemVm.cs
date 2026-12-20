namespace tp2.ViewModels;

public record UserListItemVm(string Id, string Email, string? City, int? CustomerId, IReadOnlyList<string> Roles);
