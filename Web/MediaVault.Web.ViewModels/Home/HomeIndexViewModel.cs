using MediaVault.Web.ViewModels.Media;

namespace MediaVault.Web.ViewModels.Home;

public class HomeIndexViewModel
{
    public int TotalTitles { get; set; }

    public int PrintCount { get; set; }

    public int MusicCount { get; set; }

    public int VideoCount { get; set; }

    public int AvailableCopiesCount { get; set; }

    public IEnumerable<MediaCardViewModel> FeaturedItems { get; set; } = [];
}