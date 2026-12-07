using MediaVault.Services.Data.Interfaces;
using MediaVault.Web.ViewModels.Media;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaVault.Web.Controllers;

[AllowAnonymous]
public class MediaController : BaseController
{
    private readonly IMediaService mediaService;
    private readonly ILoanService loanService;
    private readonly IWaitlistService waitlistService;

    public MediaController(
        IMediaService mediaService,
        ILoanService loanService,
        IWaitlistService waitlistService)
    {
        this.mediaService = mediaService;
        this.loanService = loanService;
        this.waitlistService = waitlistService;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] MediaCatalogQueryViewModel query)
    {
        var model = await this.mediaService.GetCatalogAsync(query);
        return this.View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        if (id == Guid.Empty)
        {
            return this.BadRequest();
        }

        var model = await this.mediaService.GetDetailsByIdAsync(id);
        if (model == null)
        {
            return this.NotFound();
        }

        if (this.IsUserAuthenticated() && this.GetUserId() is string userId)
        {
            model.UserHasActiveLoan = await this.loanService.HasActiveLoanForMediaAsync(id, userId);
            model.UserIsOnWaitlist = await this.waitlistService.IsUserOnWaitlistAsync(id, userId);
        }

        return this.View(model);
    }
}