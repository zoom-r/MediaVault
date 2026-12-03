using MediaVault.Common.Enums;
using Microsoft.EntityFrameworkCore;

namespace MediaVault.Data.Models;

[Comment("Music media item such as a CD, vinyl record, cassette, or digital release")]
public class MusicMedia: MediaItem
{
    [Comment("Format of the music media item")]
    public MusicFormat MusicFormat { get; set; }

    [Comment("Record label that released the music item")]
    public string RecordLabel { get; set; } = null!;
    
    [Comment("Total number of tracks on the music release")]
    public int TrackCount { get; set; }
    
    [Comment("Total runtime duration of the music release in minutes")]
    public int DurationMinutes { get; set; }
    
    [Comment("Record label catalog number for the release, if applicable")]
    public string? CatalogNumber { get; set; }
}