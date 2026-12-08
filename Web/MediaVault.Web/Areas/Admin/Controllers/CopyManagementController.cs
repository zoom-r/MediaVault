using MediaVault.Services.Data.Interfaces;
using MediaVault.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc;

namespace MediaVault.Web.Areas.Admin.Controllers;

public class CopyManagementController : BaseAdminController
{
    private readonly IAdminCopyService adminCopyService;

    public CopyManagementController(IAdminCopyService adminCopyService)
    {
        this.adminCopyService = adminCopyService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(Guid? mediaItemId = null, bool includeDeleted = false)
    {
        var model = await this.adminCopyService.GetCopiesAsync(mediaItemId, includeDeleted);
        return this.View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(Guid? mediaItemId = null)
    {
        var model = new PhysicalCopyInputModel
        {
            MediaItemId = mediaItemId ?? Guid.Empty,
            MediaOptions = await this.adminCopyService.GetMediaOptionsAsync(),
        };

        return this.View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PhysicalCopyInputModel model)
    {
        if (!this.ModelState.IsValid)
        {
            return await this.ReturnViewWithOptionsAsync(model);
        }

        var result = await this.adminCopyService.CreateCopyAsync(model);
        if (!result.Succeeded)
        {
            this.ModelState.AddModelError(string.Empty, result.Message);
            return await this.ReturnViewWithOptionsAsync(model);
        }

        this.SetFeedbackMessage(result);
        return this.RedirectToAction(nameof(this.Index), new { mediaItemId = model.MediaItemId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        if (id == Guid.Empty)
        {
            return this.BadRequest();
        }

        var model = await this.adminCopyService.GetCopyForEditAsync(id);
        if (model == null)
        {
            return this.NotFound();
        }

        return this.View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, PhysicalCopyInputModel model)
    {
        if (id == Guid.Empty)
        {
            return this.BadRequest();
        }

        model.Id = id;

        if (!this.ModelState.IsValid)
        {
            return await this.ReturnViewWithOptionsAsync(model);
        }

        var result = await this.adminCopyService.EditCopyAsync(id, model);
        if (!result.Succeeded)
        {
            this.ModelState.AddModelError(string.Empty, result.Message);
            return await this.ReturnViewWithOptionsAsync(model);
        }

        this.SetFeedbackMessage(result);
        return this.RedirectToAction(nameof(this.Index), new { mediaItemId = model.MediaItemId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, Guid? mediaItemId = null)
    {
        var result = await this.adminCopyService.SoftDeleteCopyAsync(id);
        this.SetFeedbackMessage(result);

        return this.RedirectToAction(nameof(this.Index), new { mediaItemId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(Guid id, Guid? mediaItemId = null)
    {
        var result = await this.adminCopyService.RestoreCopyAsync(id);
        this.SetFeedbackMessage(result);

        return this.RedirectToAction(nameof(this.Index), new { mediaItemId, includeDeleted = true });
    }

    private async Task<IActionResult> ReturnViewWithOptionsAsync(PhysicalCopyInputModel model)
    {
        model.MediaOptions = await this.adminCopyService.GetMediaOptionsAsync();
        return this.View(model);
    }
}
