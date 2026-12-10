using VKMasale.Data;

namespace VKMasale.Web.Models;

public sealed record UserListModel(List<ManagedUser> Items,long Total,List<ManagedRole> Roles,
    string? Search,string? Status,int? RoleId,int PageNumber,int PageSize);
