using MediaVault.Services.Data.Interfaces;
using MediaVault.Web.Services.Interfaces;
using MediaVault.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc;

namespace MediaVault.Web.Areas.Admin.Controllers;

public class MediaManagementController : BaseAdminController
{
    private readonly IAdminMediaService adminMediaService;
    private readonly ICoverImageService coverImageService;

    public MediaManagementController(
        IAdminMediaService adminMediaService,
        ICoverImageService coverImageService)
    {
        this.adminMediaService = adminMediaService;
        this.coverImageService = coverImageService;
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
    public async Task<IActionResult> Create(MediaFormInputModel model, IFormFile? coverImage)
    {
        model.CoverImageUrl = null;
        this.ValidateUploadedCover(coverImage);

        if (!this.ModelState.IsValid)
        {
            this.SetReuploadNoticeIfNeeded(coverImage);
            return this.View(model);
        }

        string? uploadedCoverUrl = null;
        if (coverImage != null)
        {
            var uploadResult = await this.coverImageService.SaveCoverAsync(coverImage);
            if (!uploadResult.Succeeded)
            {
                this.ModelState.AddModelError("coverImage", uploadResult.ErrorMessage ?? "Cover image upload failed.");
                return this.View(model);
            }

            uploadedCoverUrl = uploadResult.RelativeUrl;
            model.CoverImageUrl = uploadedCoverUrl;
        }

        var result = await this.adminMediaService.CreateMediaAsync(model);
        if (!result.Succeeded)
        {
            this.coverImageService.DeleteCustomCover(uploadedCoverUrl);
            model.CoverImageUrl = null;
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
    public async Task<IActionResult> Edit(
        Guid id,
        MediaFormInputModel model,
        IFormFile? coverImage,
        bool removeCoverImage = false)
    {
        if (id == Guid.Empty)
        {
            return this.BadRequest();
        }

        var existing = await this.adminMediaService.GetMediaForEditAsync(id);
        if (existing == null)
        {
            return this.NotFound();
        }

        model.Id = id;
        model.CoverImageUrl = existing.CoverImageUrl;
        this.ValidateUploadedCover(coverImage);

        if (!this.ModelState.IsValid)
        {
            this.SetReuploadNoticeIfNeeded(coverImage);
            return this.View(model);
        }

        string? uploadedCoverUrl = null;
        bool shouldDeletePrevious = false;

        if (coverImage != null)
        {
            var uploadResult = await this.coverImageService.SaveCoverAsync(coverImage);
            if (!uploadResult.Succeeded)
            {
                this.ModelState.AddModelError("coverImage", uploadResult.ErrorMessage ?? "Cover image upload failed.");
                return this.View(model);
            }

            uploadedCoverUrl = uploadResult.RelativeUrl;
            model.CoverImageUrl = uploadedCoverUrl;
            shouldDeletePrevious = true;
        }
        else if (removeCoverImage)
        {
            model.CoverImageUrl = null;
            shouldDeletePrevious = true;
        }

        var result = await this.adminMediaService.EditMediaAsync(id, model);
        if (!result.Succeeded)
        {
            this.coverImageService.DeleteCustomCover(uploadedCoverUrl);
            model.CoverImageUrl = existing.CoverImageUrl;
            this.ModelState.AddModelError(string.Empty, result.Message);
            return this.View(model);
        }

        if (shouldDeletePrevious &&
            !string.Equals(existing.CoverImageUrl, model.CoverImageUrl, StringComparison.OrdinalIgnoreCase))
        {
            this.coverImageService.DeleteCustomCover(existing.CoverImageUrl);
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

    private void ValidateUploadedCover(IFormFile? coverImage)
    {
        if (coverImage == null)
        {
            return;
        }

        string? error = this.coverImageService.ValidateCover(coverImage);
        if (error != null)
        {
            this.ModelState.AddModelError("coverImage", error);
        }
    }

    private void SetReuploadNoticeIfNeeded(IFormFile? coverImage)
    {
        if (coverImage != null && !this.ModelState.ContainsKey("coverImage"))
        {
            this.ViewData["CoverReuploadNotice"] =
                $"\"{coverImage.FileName}\" was cleared by your browser because another field failed validation. Please re-select the cover image before saving.";
        }
    }
}
