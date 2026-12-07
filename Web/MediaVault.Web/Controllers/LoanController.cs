using MediaVault.Common;
using MediaVault.Services.Data.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaVault.Web.Controllers;

[Authorize]
public class LoanController : BaseController
{
    private readonly ILoanService loanService;

    public LoanController(ILoanService loanService)
    {
        this.loanService = loanService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        string? userId = this.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return this.Challenge();
        }

        var loans = await this.loanService.GetUserLoansAsync(userId);
        return this.View(loans);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reserve(Guid mediaItemId)
    {
        string? userId = this.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return this.Challenge();
        }

        var result = await this.loanService.ReserveCopyAsync(mediaItemId, userId);
        this.TempData[result.Succeeded
            ? GeneralApplicationConstants.SuccessMessageKey
            : GeneralApplicationConstants.ErrorMessageKey] = result.Message;

        return result.Succeeded
            ? this.RedirectToAction(nameof(this.Index))
            : this.RedirectToAction(nameof(MediaController.Details), "Media", new { id = mediaItemId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(Guid loanId)
    {
        string? userId = this.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return this.Challenge();
        }

        var result = await this.loanService.ReturnLoanAsync(loanId, userId);
        this.TempData[result.Succeeded
            ? GeneralApplicationConstants.SuccessMessageKey
            : GeneralApplicationConstants.ErrorMessageKey] = result.Message;

        return this.RedirectToAction(nameof(this.Index));
    }
}