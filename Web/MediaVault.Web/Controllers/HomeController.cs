using System.Diagnostics;
using MediaVault.Services.Data.Interfaces;
using Microsoft.AspNetCore.Mvc;
using MediaVault.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;

namespace MediaVault.Web.Controllers;

[AllowAnonymous]
public class HomeController : BaseController
{
    private readonly IMediaService mediaService;

    public HomeController(IMediaService mediaService)
    {
        this.mediaService = mediaService;
    }
    
    public async Task<IActionResult> Index()
    {
        var model = await this.mediaService.GetHomeSummaryAsync();
        return this.View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
