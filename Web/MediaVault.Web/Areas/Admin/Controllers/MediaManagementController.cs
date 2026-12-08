using MediaVault.Services.Data.Interfaces;
using MediaVault.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc;

namespace MediaVault.Web.Areas.Admin.Controllers;

public class MediaManagementController : BaseAdminController
{
    private readonly IAdminMediaService adminMediaService;

    public MediaManagementController(IAdminMediaService adminMediaService)
    {
        this.adminMediaService = adminMediaService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? searchTerm = null,
        string? category = null,
        bool includeDeleted = false)
    {
        this.ViewData["SearchTerm"] = searchTerm;
        this.ViewData["Category"] = category;
        this.ViewData["IncludeDeleted"] = includeDeleted;

        var items = await this.adminMediaService.GetAllMediaForAdminAsync(searchTerm, category, includeDeleted);
        return this.View(items);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return this.View(new MediaFormInputModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MediaFormInputModel model)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View(model);
        }

        var result = await this.adminMediaService.CreateMediaAsync(model);
        if (!result.Succeeded)
        {
            this.ModelState.AddModelError(string.Empty, result.Message);
            return this.View(model);
        }

        this.SetFeedbackMessage(result);
        return this.RedirectToAction(nameof(this.Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        if (id == Guid.Empty)
        {
            return this.BadRequest();
        }

        var model = await this.adminMediaService.GetMediaForEditAsync(id);
        if (model == null)
        {
            return this.NotFound();
        }

        return this.View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, MediaFormInputModel model)
    {
        if (id == Guid.Empty)
        {
            return this.BadRequest();
        }

        model.Id = id;

        if (!this.ModelState.IsValid)
        {
            return this.View(model);
        }

        var result = await this.adminMediaService.EditMediaAsync(id, model);
        if (!result.Succeeded)
        {
            this.ModelState.AddModelError(string.Empty, result.Message);
            return this.View(model);
        }

        this.SetFeedbackMessage(result);
        return this.RedirectToAction(nameof(this.Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await this.adminMediaService.SoftDeleteMediaAsync(id);
        this.SetFeedbackMessage(result);

        return this.RedirectToAction(nameof(this.Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(Guid id)
    {
        var result = await this.adminMediaService.RestoreMediaAsync(id);
        this.SetFeedbackMessage(result);

        return this.RedirectToAction(nameof(this.Index), new { includeDeleted = true });
    }
}
