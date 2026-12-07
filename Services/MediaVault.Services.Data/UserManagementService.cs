using MediaVault.Common;
using MediaVault.Common.Enums;
using MediaVault.Data.Models;
using MediaVault.Data.Repository.Contracts;
using MediaVault.Services.Data.Interfaces;
using MediaVault.Services.Data.Models;
using MediaVault.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediaVault.Services.Data;

public class UserManagementService : IUserManagementService
{
    private readonly UserManager<ApplicationUser> userManager;
    private readonly IRepository<Loan> loanRepository;

    public UserManagementService(
        UserManager<ApplicationUser> userManager,
        IRepository<Loan> loanRepository)
    {
        this.userManager = userManager;
        this.loanRepository = loanRepository;
    }

    public async Task<IEnumerable<AdminUserViewModel>> GetAllUsersAsync(string currentAdminId)
    {
        List<ApplicationUser> users = await this.userManager.Users
            .OrderBy(u => u.Email)
            .ToListAsync();

        Dictionary<string, int> activeLoanCounts = await this.loanRepository
            .GetAll()
            .Where(l => l.Status == LoanStatus.Active ||
                        l.Status == LoanStatus.Overdue ||
                        l.Status == LoanStatus.Reserved)
            .GroupBy(l => l.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count);

        var result = new List<AdminUserViewModel>(users.Count);

        foreach (ApplicationUser user in users)
        {
            IList<string> roles = await this.userManager.GetRolesAsync(user);
            activeLoanCounts.TryGetValue(user.Id, out int activeLoansCount);

            result.Add(new AdminUserViewModel
            {
                Id = user.Id,
                Email = user.Email ?? user.UserName ?? string.Empty,
                FullName = $"{user.FirstName} {user.LastName}".Trim(),
                Roles = roles.OrderBy(r => r).ToList(),
                ActiveLoansCount = activeLoansCount,
                IsAdministrator = roles.Contains(GeneralApplicationConstants.AdministratorRoleName),
                IsCurrentUser = user.Id == currentAdminId,
            });
        }

        return result;
    }

    public async Task<ServiceResult> PromoteToAdminAsync(string targetUserId)
    {
        if (string.IsNullOrWhiteSpace(targetUserId))
        {
            return ServiceResult.Failure("Invalid user identifier.");
        }

        ApplicationUser? user = await this.userManager.FindByIdAsync(targetUserId);
        if (user == null)
        {
            return ServiceResult.Failure("User not found.");
        }

        if (await this.userManager.IsInRoleAsync(user, GeneralApplicationConstants.AdministratorRoleName))
        {
            return ServiceResult.Failure($"{user.Email} is already an Administrator.");
        }

        IdentityResult addResult = await this.userManager.AddToRoleAsync(
            user,
            GeneralApplicationConstants.AdministratorRoleName);

        if (!addResult.Succeeded)
        {
            return ServiceResult.Failure(
                string.Join(" ", addResult.Errors.Select(e => e.Description)));
        }

        return ServiceResult.Success($"Promoted {user.Email} to Administrator.");
    }

    public async Task<ServiceResult> DemoteFromAdminAsync(string targetUserId, string currentAdminId)
    {
        if (string.IsNullOrWhiteSpace(targetUserId))
        {
            return ServiceResult.Failure("Invalid user identifier.");
        }

        if (targetUserId == currentAdminId)
        {
            return ServiceResult.Failure("You cannot remove your own Administrator role.");
        }

        ApplicationUser? user = await this.userManager.FindByIdAsync(targetUserId);
        if (user == null)
        {
            return ServiceResult.Failure("User not found.");
        }

        if (!await this.userManager.IsInRoleAsync(user, GeneralApplicationConstants.AdministratorRoleName))
        {
            return ServiceResult.Failure($"{user.Email} is not currently an Administrator.");
        }

        IList<ApplicationUser> admins = await this.userManager
            .GetUsersInRoleAsync(GeneralApplicationConstants.AdministratorRoleName);

        if (admins.Count <= 1 && admins.Any(a => a.Id == targetUserId))
        {
            return ServiceResult.Failure("At least one Administrator account must remain.");
        }

        IdentityResult removeResult = await this.userManager.RemoveFromRoleAsync(
            user,
            GeneralApplicationConstants.AdministratorRoleName);

        if (!removeResult.Succeeded)
        {
            return ServiceResult.Failure(
                string.Join(" ", removeResult.Errors.Select(e => e.Description)));
        }

        if (!await this.userManager.IsInRoleAsync(user, GeneralApplicationConstants.UserRoleName))
        {
            await this.userManager.AddToRoleAsync(user, GeneralApplicationConstants.UserRoleName);
        }

        return ServiceResult.Success($"Removed Administrator role from {user.Email}.");
    }
}
