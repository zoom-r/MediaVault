using MediaVault.Common;
using MediaVault.Common.Enums;
using MediaVault.Data.Models;
using MediaVault.Data.Repository.Contracts;
using MediaVault.Services.Data.Interfaces;
using MediaVault.Web.ViewModels.Home;
using MediaVault.Web.ViewModels.Media;
using Microsoft.EntityFrameworkCore;

namespace MediaVault.Services.Data;

public class MediaService : IMediaService
{
    private readonly IRepository<MediaItem> mediaRepository;
    private readonly IRepository<PhysicalCopy> copyRepository;

    public MediaService(
        IRepository<MediaItem> mediaRepository,
        IRepository<PhysicalCopy> copyRepository)
    {
        this.mediaRepository = mediaRepository;
        this.copyRepository = copyRepository;
    }

    public async Task<MediaCatalogQueryViewModel> GetCatalogAsync(MediaCatalogQueryViewModel query)
    {
        // 1. Start with read-only (AsNoTracking) non-deleted items
        IQueryable<MediaItem> itemsQuery = this.mediaRepository
            .GetAll()
            .Where(m => !m.IsDeleted);

        // 2. Category filter via EF Core TPH 'is' pattern (translates to MediaType = '...')
        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            itemsQuery = query.Category.Trim().ToLower() switch
            {
                "print" => itemsQuery.Where(m => m is PrintMedia),
                "music" => itemsQuery.Where(m => m is MusicMedia),
                "video" => itemsQuery.Where(m => m is VideoMedia),
                _ => itemsQuery,
            };
        }

        // 3. Search filter (Title or Creator)
        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            string term = query.SearchTerm.Trim().ToLower();
            itemsQuery = itemsQuery.Where(m =>
                m.Title.ToLower().Contains(term) ||
                m.Creator.ToLower().Contains(term));
        }

        // 4. Genre filter
        if (!string.IsNullOrWhiteSpace(query.Genre))
        {
            string genre = query.Genre.Trim().ToLower();
            itemsQuery = itemsQuery.Where(m => m.Genre.ToLower() == genre);
        }

        // 5. Only-available filter
        if (query.OnlyAvailable)
        {
            itemsQuery = itemsQuery.Where(m =>
                m.PhysicalCopies.Any(pc => !pc.IsDeleted && pc.Status == CopyStatus.Available));
        }

        // 6. Sorting
        itemsQuery = query.SortBy?.ToLower() switch
        {
            "title" => itemsQuery.OrderBy(m => m.Title),
            "year_desc" => itemsQuery.OrderByDescending(m => m.ReleaseYear).ThenBy(m => m.Title),
            "year_asc" => itemsQuery.OrderBy(m => m.ReleaseYear).ThenBy(m => m.Title),
            _ => itemsQuery.OrderByDescending(m => m.CreatedOn).ThenBy(m => m.Title),
        };

        // 7. Count BEFORE Skip/Take so TotalPages reflects the filtered dataset
        int pageSize = query.PageSize <= 0
            ? GeneralApplicationConstants.DefaultPageSize
            : query.PageSize;

        int totalItems = await itemsQuery.CountAsync();
        int totalPages = totalItems == 0 ? 1 : (int)Math.Ceiling((double)totalItems / pageSize);
        int currentPage = Math.Clamp(query.CurrentPage, 1, totalPages);

        // 8. Fetch ONLY the current page (with non-deleted copies included)
        List<MediaItem> pageEntities = await itemsQuery
            .Include(m => m.PhysicalCopies.Where(pc => !pc.IsDeleted))
            .Skip((currentPage - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // 9. Populate return ViewModel using polymorphic helper MapToCardViewModel(...)
        query.PageSize = pageSize;
        query.TotalItems = totalItems;
        query.CurrentPage = currentPage;
        query.AvailableGenres = await this.GetDistinctGenresAsync();
        query.Items = pageEntities.Select(MapToCardViewModel).ToList();

        return query;
    }

    public async Task<MediaDetailsViewModel?> GetDetailsByIdAsync(Guid id)
    {
        MediaItem? mediaItem = await this.mediaRepository
            .GetAll()
            .Where(m => !m.IsDeleted && m.Id == id)
            .Include(m => m.PhysicalCopies.Where(pc => !pc.IsDeleted))
            .Include(m => m.WaitlistEntries.Where(w => w.Status == WaitlistStatus.Waiting))
            .FirstOrDefaultAsync();

        if (mediaItem == null)
        {
            return null;
        }

        var (mediaType, formatLabel) = GetMediaTypeAndFormat(mediaItem);

        var model = new MediaDetailsViewModel
        {
            Id = mediaItem.Id,
            Title = mediaItem.Title,
            Creator = mediaItem.Creator,
            Genre = mediaItem.Genre,
            ReleaseYear = mediaItem.ReleaseYear,
            Description = mediaItem.Description,
            CoverImageUrl = mediaItem.CoverImageUrl,
            MediaType = mediaType,
            FormatLabel = formatLabel,
            TotalCopies = mediaItem.PhysicalCopies.Count,
            AvailableCopies = mediaItem.PhysicalCopies.Count(pc => pc.Status == CopyStatus.Available),
            WaitlistCount = mediaItem.WaitlistEntries.Count,
            Copies = mediaItem.PhysicalCopies
                .OrderBy(pc => pc.InventoryNumber)
                .Select(pc => new PhysicalCopyViewModel
                {
                    Id = pc.Id,
                    InventoryNumber = pc.InventoryNumber,
                    Condition = pc.Condition,
                    Status = pc.Status,
                    ShelfLocation = pc.ShelfLocation,
                    Notes = pc.Notes,
                })
                .ToList(),
        };

        switch (mediaItem)
        {
            case PrintMedia print:
                model.ISBN = print.ISBN;
                model.Publisher = print.Publisher;
                model.PageCount = print.PageCount;
                model.Edition = print.Edition;
                break;

            case MusicMedia music:
                model.RecordLabel = music.RecordLabel;
                model.TrackCount = music.TrackCount;
                model.DurationMinutes = music.DurationMinutes;
                model.CatalogNumber = music.CatalogNumber;
                break;

            case VideoMedia video:
                model.Studio = video.Studio;
                model.RuntimeMinutes = video.RuntimeMinutes;
                model.IsSeries = video.IsSeries;
                model.SeasonNumber = video.SeasonNumber;
                model.RegionCode = video.RegionCode;
                break;
        }

        return model;
    }

    public async Task<HomeIndexViewModel> GetHomeSummaryAsync()
    {
        IQueryable<MediaItem> activeMedia = this.mediaRepository
            .GetAll()
            .Where(m => !m.IsDeleted);

        int totalTitles = await activeMedia.CountAsync();
        int printCount = await activeMedia.CountAsync(m => m is PrintMedia);
        int musicCount = await activeMedia.CountAsync(m => m is MusicMedia);
        int videoCount = await activeMedia.CountAsync(m => m is VideoMedia);

        int availableCopiesCount = await this.copyRepository
            .GetAll()
            .CountAsync(pc => !pc.IsDeleted && !pc.MediaItem.IsDeleted && pc.Status == CopyStatus.Available);

        List<MediaItem> latestItems = await activeMedia
            .Include(m => m.PhysicalCopies.Where(pc => !pc.IsDeleted))
            .OrderByDescending(m => m.CreatedOn)
            .ThenBy(m => m.Title)
            .Take(4)
            .ToListAsync();

        return new HomeIndexViewModel
        {
            TotalTitles = totalTitles,
            PrintCount = printCount,
            MusicCount = musicCount,
            VideoCount = videoCount,
            AvailableCopiesCount = availableCopiesCount,
            FeaturedItems = latestItems.Select(MapToCardViewModel).ToList(),
        };
    }

    public async Task<IEnumerable<string>> GetDistinctGenresAsync()
    {
        return await this.mediaRepository
            .GetAll()
            .Where(m => !m.IsDeleted)
            .Select(m => m.Genre)
            .Distinct()
            .OrderBy(g => g)
            .ToListAsync();
    }

    private static MediaCardViewModel MapToCardViewModel(MediaItem item)
    {
        var (mediaType, formatLabel) = GetMediaTypeAndFormat(item);

        return new MediaCardViewModel
        {
            Id = item.Id,
            Title = item.Title,
            Creator = item.Creator,
            Genre = item.Genre,
            ReleaseYear = item.ReleaseYear,
            CoverImageUrl = item.CoverImageUrl,
            MediaType = mediaType,
            FormatLabel = formatLabel,
            TotalCopies = item.PhysicalCopies.Count,
            AvailableCopies = item.PhysicalCopies.Count(pc => pc.Status == CopyStatus.Available),
        };
    }

    private static (string MediaType, string FormatLabel) GetMediaTypeAndFormat(MediaItem item)
        => item switch
        {
            PrintMedia p => (EntityValidationConstants.MediaItem.PrintDiscriminatorValue, FormatEnumLabel(p.PrintFormat)),
            MusicMedia m => (EntityValidationConstants.MediaItem.MusicDiscriminatorValue, FormatEnumLabel(m.MusicFormat)),
            VideoMedia v => (EntityValidationConstants.MediaItem.VideoDiscriminatorValue, FormatEnumLabel(v.VideoFormat)),
            _ => ("Unknown", "Unknown"),
        };

    private static string FormatEnumLabel(Enum value) => value switch
    {
        PrintFormat.HardcoverBook => "Hardcover Book",
        PrintFormat.PaperbackBook => "Paperback Book",
        PrintFormat.ComicBook => "Comic Book",
        PrintFormat.GraphicNovel => "Graphic Novel",
        MusicFormat.VinylLP => "Vinyl LP",
        MusicFormat.VinylEP => "Vinyl EP",
        MusicFormat.AudioCD => "Audio CD",
        VideoFormat.UltraHD4K => "4K UHD",
        VideoFormat.BluRay => "Blu-ray",
        _ => value.ToString(),
    };
}
