using MediaVault.Common.Enums;
using Microsoft.EntityFrameworkCore;

namespace MediaVault.Data.Models;

[Comment("Queue entry tracking a user waiting for an available copy of a media item")]
public class WaitlistEntry
{
    [Comment("Waitlist entry ID")]
    public Guid Id { get; set; } =  Guid.NewGuid();
    
    [Comment("Foreign key referencing the requested media item")] 
    public Guid MediaItemId { get; set; }

    [Comment("Media item the user is waiting to borrow")]
    public virtual MediaItem MediaItem { get; set; } = null!;

    [Comment("Foreign key referencing the user in the waitlist queue")]
    public string UserId { get; set; } = null!;

    [Comment("Application user waiting in the queue")]
    public virtual ApplicationUser User { get; set; } = null!;

    [Comment("UTC timestamp when the user joined the waitlist")]
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

    [Comment("Current status of the waitlist entry")]
    public WaitlistStatus Status { get; set; } = WaitlistStatus.Waiting;
    
    [Comment("UTC timestamp when the user was notified that a copy became available, if notified")]
    public DateTime? NotifiedAt { get; set; }
    
    [Comment("UTC timestamp when the pickup/claim window for a notified entry expires, if applicable")]
    public DateTime? ExpiresAt { get; set; }
}