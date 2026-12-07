using MediaVault.Services.Data.Models;
using MediaVault.Web.ViewModels.Admin;

namespace MediaVault.Services.Data.Interfaces;

public interface IAdminMediaService
{
    Task<AdminDashboardViewModel> GetDashboardStatsAsync();

    Task<IEnumerable<AdminMediaListItemViewModel>> GetAllMediaForAdminAsync(
        string? searchTerm = null,
        string? category = null,
        bool includeDeleted = false);

    Task<ServiceResult> CreateMediaAsync(MediaFormInputModel model);

    Task<MediaFormInputModel?> GetMediaForEditAsync(Guid id);

    Task<ServiceResult> EditMediaAsync(Guid id, MediaFormInputModel model);

    Task<ServiceResult> SoftDeleteMediaAsync(Guid id);

    Task<ServiceResult> RestoreMediaAsync(Guid id);
}
