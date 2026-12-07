using MediaVault.Services.Data.Models;
using MediaVault.Web.ViewModels.Waitlist;

namespace MediaVault.Services.Data.Interfaces;

public interface IWaitlistService
{
    Task<IEnumerable<UserWaitlistEntryViewModel>> GetUserWaitlistAsync(string userId);

    Task<ServiceResult> JoinWaitlistAsync(Guid mediaItemId, string userId);

    Task<ServiceResult> LeaveWaitlistAsync(Guid waitlistEntryId, string userId);

    Task<ServiceResult> ClaimNotifiedWaitlistAsync(Guid waitlistEntryId, string userId);

    Task<bool> IsUserOnWaitlistAsync(Guid mediaItemId, string userId);
}