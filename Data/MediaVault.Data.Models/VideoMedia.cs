using MediaVault.Common.Enums;
using Microsoft.EntityFrameworkCore;

namespace MediaVault.Data.Models;

[Comment("Video media item such as a movie, TV series season, or disc release")]
public class VideoMedia: MediaItem
{
    [Comment("Format of the video media item")]
    public VideoFormat VideoFormat { get; set; }

    [Comment("Production studio or distributor for the video item")] 
    public string Studio { get; set; } = null!;
    
    [Comment("Runtime duration of the video item in minutes")] 
    public int RuntimeMinutes { get; set; }

    [Comment("Indicates whether the video item is a multi-episode series or season")]
    public bool IsSeries { get; set; } = false;
    
    [Comment("Season number when the video item is part of a series, if applicable")]
    public int? SeasonNumber { get; set; }
    
    [Comment("Playback region code for physical video media, if applicable")] 
    public string? RegionCode { get; set; }
}