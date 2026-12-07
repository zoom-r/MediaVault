using MediaVault.Services.Data.Models;
using MediaVault.Web.ViewModels.Admin;

namespace MediaVault.Services.Data.Interfaces;

public interface IAdminCopyService
{
    Task<AdminCopyListViewModel> GetCopiesAsync(Guid? mediaItemId = null, bool includeDeleted = false);

    Task<IEnumerable<MediaSelectOptionViewModel>> GetMediaOptionsAsync();

    Task<ServiceResult> CreateCopyAsync(PhysicalCopyInputModel model);

    Task<PhysicalCopyInputModel?> GetCopyForEditAsync(Guid id);

    Task<ServiceResult> EditCopyAsync(Guid id, PhysicalCopyInputModel model);

    Task<ServiceResult> SoftDeleteCopyAsync(Guid id);

    Task<ServiceResult> RestoreCopyAsync(Guid id);
}
