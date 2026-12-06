using MediaVault.Web.ViewModels.Home;
using MediaVault.Web.ViewModels.Media;

namespace MediaVault.Services.Data.Interfaces;

public interface IMediaService
{
    Task<MediaCatalogQueryViewModel> GetCatalogAsync(MediaCatalogQueryViewModel query);

    Task<MediaDetailsViewModel?> GetDetailsByIdAsync(Guid id);

    Task<HomeIndexViewModel> GetHomeSummaryAsync();

    Task<IEnumerable<string>> GetDistinctGenresAsync();
}