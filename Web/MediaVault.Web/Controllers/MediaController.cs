using MediaVault.Services.Data.Interfaces;
using MediaVault.Web.ViewModels.Media;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaVault.Web.Controllers;

[AllowAnonymous]
public class MediaController : BaseController
{
    private readonly IMediaService mediaService;

    public MediaController(IMediaService mediaService)
    {
        this.mediaService = mediaService;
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

        return this.View(model);
    }
}