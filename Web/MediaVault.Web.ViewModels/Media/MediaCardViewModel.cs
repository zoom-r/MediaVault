namespace MediaVault.Web.ViewModels.Media;

public class MediaCardViewModel
{
    public Guid Id { get; set; }

    public string Title { get; set; } = null!;

    public string Creator { get; set; } = null!;

    public string Genre { get; set; } = null!;

    public int ReleaseYear { get; set; }

    public string? CoverImageUrl { get; set; }

    public string MediaType { get; set; } = null!; // "Print", "Music", "Video"

    public string FormatLabel { get; set; } = null!; // e.g., "Hardcover Book", "Vinyl LP", "4K UHD"

    public int TotalCopies { get; set; }

    public int AvailableCopies { get; set; }

    public bool IsAvailable => this.AvailableCopies > 0;
}