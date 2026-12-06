using MediaVault.Common;

namespace MediaVault.Web.ViewModels.Media;

public class MediaCatalogQueryViewModel
{
    public string? SearchTerm { get; set; }

    public string? Category { get; set; } // null/empty = All, "Print", "Music", "Video"

    public string? Genre { get; set; }

    public bool OnlyAvailable { get; set; }

    public string? SortBy { get; set; } // "newest", "title", "year_desc", "year_asc"

    public int CurrentPage { get; set; } = 1;

    public int PageSize { get; set; } = GeneralApplicationConstants.DefaultPageSize;

    public int TotalItems { get; set; }

    public int TotalPages
        => this.TotalItems == 0
            ? 1
            : (int)Math.Ceiling((double)this.TotalItems / this.PageSize);

    public bool HasPreviousPage => this.CurrentPage > 1;

    public bool HasNextPage => this.CurrentPage < this.TotalPages;

    public IEnumerable<string> AvailableGenres { get; set; } = [];

    public IEnumerable<MediaCardViewModel> Items { get; set; } = [];
}