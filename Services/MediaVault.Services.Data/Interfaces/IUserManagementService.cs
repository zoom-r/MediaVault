using MediaVault.Services.Data.Models;
using MediaVault.Web.ViewModels.Admin;

namespace MediaVault.Services.Data.Interfaces;

public interface IUserManagementService
{
    Task<IEnumerable<AdminUserViewModel>> GetAllUsersAsync(string currentAdminId);

    Task<ServiceResult> PromoteToAdminAsync(string targetUserId);

    Task<ServiceResult> DemoteFromAdminAsync(string targetUserId, string currentAdminId);
}
