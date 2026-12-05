using MediaVault.Data.Models.Contracts;
using Microsoft.EntityFrameworkCore;

namespace MediaVault.Data.Models;

[Comment("Base abstract entity for catalog media items using Table-Per-Hierarchy (TPH)")]
public abstract class MediaItem: IDeletableEntity
{
    [Comment("Media ID")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Comment("Media title")]
    public string Title { get; set; } = null!;

    [Comment("Media creator")] 
    public string Creator { get; set; } = null!;

    [Comment("Media genre")]
    public string Genre { get; set; } = null!;
    
    [Comment("The year this media was released")]
    public int ReleaseYear { get; set; }

    [Comment("Media description")]
    public string Description { get; set; } = null!;

    [Comment("The URL of the cover image for this media")]
    public string? CoverImageUrl { get; set; }

    [Comment("UTC timestamp of the date and time this media was created")]
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

    [Comment("Soft-delete flag indicating whether this media item is deleted")] 
    public bool IsDeleted { get; set; } = false;

    [Comment("All physical units of this media")]
    public virtual ICollection<PhysicalCopy> PhysicalCopies { get; set; } = new HashSet<PhysicalCopy>();

    [Comment("Waitlist entries queued for this media item")] 
    public virtual ICollection<WaitlistEntry> WaitlistEntries { get; set; } = new HashSet<WaitlistEntry>();
}