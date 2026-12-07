using MediaVault.Common;
using MediaVault.Services.Data.Interfaces;
using MediaVault.Services.Data.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaVault.Web.Controllers;

[Authorize]
public class WaitlistController : BaseController
{
    private readonly IWaitlistService waitlistService;

    public WaitlistController(IWaitlistService waitlistService)
    {
        this.waitlistService = waitlistService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        string? userId = this.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return this.Challenge();
        }

        var entries = await this.waitlistService.GetUserWaitlistAsync(userId);
        return this.View(entries);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Join(Guid mediaItemId)
    {
        string? userId = this.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return this.Challenge();
        }

        var result = await this.waitlistService.JoinWaitlistAsync(mediaItemId, userId);
        this.SetFeedbackMessage(result);

        return result.Succeeded
            ? this.RedirectToAction(nameof(this.Index))
            : this.RedirectToAction(nameof(MediaController.Details), "Media", new { id = mediaItemId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Leave(Guid waitlistEntryId)
    {
        string? userId = this.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return this.Challenge();
        }

        var result = await this.waitlistService.LeaveWaitlistAsync(waitlistEntryId, userId);
        this.SetFeedbackMessage(result);

        return this.RedirectToAction(nameof(this.Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Claim(Guid waitlistEntryId)
    {
        string? userId = this.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return this.Challenge();
        }

        var result = await this.waitlistService.ClaimNotifiedWaitlistAsync(waitlistEntryId, userId);
        this.SetFeedbackMessage(result);

        return result.Succeeded
            ? this.RedirectToAction(nameof(LoanController.Index), "Loan")
            : this.RedirectToAction(nameof(this.Index));
    }

    private void SetFeedbackMessage(ServiceResult result)
    {
        this.TempData[result.Succeeded
            ? GeneralApplicationConstants.SuccessMessageKey
            : GeneralApplicationConstants.ErrorMessageKey] = result.Message;
    }
}
