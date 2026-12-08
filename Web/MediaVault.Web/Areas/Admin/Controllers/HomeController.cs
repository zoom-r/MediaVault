using MediaVault.Services.Data.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MediaVault.Web.Areas.Admin.Controllers;

public class HomeController : BaseAdminController
{
    private readonly IAdminMediaService adminMediaService;

    public HomeController(IAdminMediaService adminMediaService)
    {
        this.adminMediaService = adminMediaService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var stats = await this.adminMediaService.GetDashboardStatsAsync();
        return this.View(stats);
    }
}
