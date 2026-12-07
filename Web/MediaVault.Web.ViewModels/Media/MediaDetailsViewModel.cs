namespace MediaVault.Web.ViewModels.Media;

public class MediaDetailsViewModel
{
    public Guid Id { get; set; }

    public string Title { get; set; } = null!;

    public string Creator { get; set; } = null!;

    public string Genre { get; set; } = null!;

    public int ReleaseYear { get; set; }

    public string Description { get; set; } = null!;

    public string? CoverImageUrl { get; set; }

    public string MediaType { get; set; } = null!;

    public string FormatLabel { get; set; } = null!;

    // Print-specific metadata
    public string? ISBN { get; set; }
    public string? Publisher { get; set; }
    public int? PageCount { get; set; }
    public string? Edition { get; set; }

    // Music-specific metadata
    public string? RecordLabel { get; set; }
    public int? TrackCount { get; set; }
    public int? DurationMinutes { get; set; }
    public string? CatalogNumber { get; set; }

    // Video-specific metadata
    public string? Studio { get; set; }
    public int? RuntimeMinutes { get; set; }
    public bool? IsSeries { get; set; }
    public int? SeasonNumber { get; set; }
    public string? RegionCode { get; set; }

    public int TotalCopies { get; set; }

    public int AvailableCopies { get; set; }

    public bool IsAvailable => this.AvailableCopies > 0;
    
    public bool UserHasActiveLoan { get; set; }
    public bool UserIsOnWaitlist { get; set; }

    public int WaitlistCount { get; set; }

    public IEnumerable<PhysicalCopyViewModel> Copies { get; set; } = [];
}