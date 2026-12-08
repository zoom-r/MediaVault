using MediaVault.Services.Data.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MediaVault.Web.Areas.Admin.Controllers;

public class UserManagementController : BaseAdminController
{
    private readonly IUserManagementService userManagementService;

    public UserManagementController(IUserManagementService userManagementService)
    {
        this.userManagementService = userManagementService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        string? currentAdminId = this.GetUserId();
        if (string.IsNullOrEmpty(currentAdminId))
        {
            return this.Challenge();
        }

        var users = await this.userManagementService.GetAllUsersAsync(currentAdminId);
        return this.View(users);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Promote(string userId)
    {
        var result = await this.userManagementService.PromoteToAdminAsync(userId);
        this.SetFeedbackMessage(result);

        return this.RedirectToAction(nameof(this.Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Demote(string userId)
    {
        string? currentAdminId = this.GetUserId();
        if (string.IsNullOrEmpty(currentAdminId))
        {
            return this.Challenge();
        }

        var result = await this.userManagementService.DemoteFromAdminAsync(userId, currentAdminId);
        this.SetFeedbackMessage(result);

        return this.RedirectToAction(nameof(this.Index));
    }
}
