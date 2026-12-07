using MediaVault.Common.Enums;

namespace MediaVault.Web.ViewModels.Waitlist;

public class UserWaitlistEntryViewModel
{
    public Guid WaitlistEntryId { get; set; }

    public Guid MediaItemId { get; set; }

    public string Title { get; set; } = null!;

    public string Creator { get; set; } = null!;

    public string MediaType { get; set; } = null!;

    public string? CoverImageUrl { get; set; }

    public DateTime RequestedAt { get; set; }

    public WaitlistStatus Status { get; set; }

    public int? QueuePosition { get; set; } // 1-based position while Status == Waiting

    public DateTime? NotifiedAt { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public bool CanClaim
        => this.Status == WaitlistStatus.Notified &&
           (!this.ExpiresAt.HasValue || this.ExpiresAt.Value >= DateTime.UtcNow);

    public bool CanLeave
        => this.Status == WaitlistStatus.Waiting || this.Status == WaitlistStatus.Notified;
}