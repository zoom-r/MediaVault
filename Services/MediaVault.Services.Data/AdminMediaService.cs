using MediaVault.Common;
using MediaVault.Common.Enums;
using MediaVault.Data.Models;
using MediaVault.Data.Repository.Contracts;
using MediaVault.Services.Data.Interfaces;
using MediaVault.Services.Data.Models;
using MediaVault.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediaVault.Services.Data;

public class AdminMediaService : IAdminMediaService
{
    private readonly IRepository<MediaItem> mediaRepository;
    private readonly IRepository<PhysicalCopy> copyRepository;
    private readonly IRepository<Loan> loanRepository;
    private readonly IRepository<WaitlistEntry> waitlistRepository;
    private readonly UserManager<ApplicationUser> userManager;

    public AdminMediaService(
        IRepository<MediaItem> mediaRepository,
        IRepository<PhysicalCopy> copyRepository,
        IRepository<Loan> loanRepository,
        IRepository<WaitlistEntry> waitlistRepository,
        UserManager<ApplicationUser> userManager)
    {
        this.mediaRepository = mediaRepository;
        this.copyRepository = copyRepository;
        this.loanRepository = loanRepository;
        this.waitlistRepository = waitlistRepository;
        this.userManager = userManager;
    }

    public async Task<AdminDashboardViewModel> GetDashboardStatsAsync()
    {
        int totalMediaItems = await this.mediaRepository.GetAll().CountAsync();
        int activeMediaItems = await this.mediaRepository.GetAll().CountAsync(m => !m.IsDeleted);
        int totalPhysicalCopies = await this.copyRepository.GetAll().CountAsync(pc => !pc.IsDeleted);
        int availableCopies = await this.copyRepository.GetAll().CountAsync(pc => !pc.IsDeleted && pc.Status == CopyStatus.Available);
        int activeLoansCount = await this.loanRepository.GetAll().CountAsync(l =>
            l.Status == LoanStatus.Active ||
            l.Status == LoanStatus.Overdue ||
            l.Status == LoanStatus.Reserved);
        int activeWaitlistCount = await this.waitlistRepository.GetAll().CountAsync(w =>
            w.Status == WaitlistStatus.Waiting ||
            w.Status == WaitlistStatus.Notified);
        int totalUsersCount = await this.userManager.Users.CountAsync();

        return new AdminDashboardViewModel
        {
            TotalMediaItems = totalMediaItems,
            ActiveMediaItems = activeMediaItems,
            TotalPhysicalCopies = totalPhysicalCopies,
            AvailableCopies = availableCopies,
            ActiveLoansCount = activeLoansCount,
            ActiveWaitlistCount = activeWaitlistCount,
            TotalUsersCount = totalUsersCount,
        };
    }

    public async Task<IEnumerable<AdminMediaListItemViewModel>> GetAllMediaForAdminAsync(
        string? searchTerm = null,
        string? category = null,
        bool includeDeleted = false)
    {
        IQueryable<MediaItem> query = this.mediaRepository
            .GetAll()
            .Include(m => m.PhysicalCopies);

        if (!includeDeleted)
        {
            query = query.Where(m => !m.IsDeleted);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            string normalizedSearch = searchTerm.Trim().ToLower();
            query = query.Where(m =>
                m.Title.ToLower().Contains(normalizedSearch) ||
                m.Creator.ToLower().Contains(normalizedSearch) ||
                m.Genre.ToLower().Contains(normalizedSearch));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = category.Trim() switch
            {
                EntityValidationConstants.MediaItem.PrintDiscriminatorValue => query.Where(m => m is PrintMedia),
                EntityValidationConstants.MediaItem.MusicDiscriminatorValue => query.Where(m => m is MusicMedia),
                EntityValidationConstants.MediaItem.VideoDiscriminatorValue => query.Where(m => m is VideoMedia),
                _ => query,
            };
        }

        List<MediaItem> items = await query
            .OrderBy(m => m.IsDeleted)
            .ThenBy(m => m.Title)
            .ToListAsync();

        return items.Select(m =>
        {
            var activeCopies = m.PhysicalCopies.Where(pc => !pc.IsDeleted).ToList();

            return new AdminMediaListItemViewModel
            {
                Id = m.Id,
                Title = m.Title,
                Creator = m.Creator,
                Genre = m.Genre,
                MediaType = GetMediaTypeName(m),
                ReleaseYear = m.ReleaseYear,
                TotalCopies = activeCopies.Count,
                AvailableCopies = activeCopies.Count(pc => pc.Status == CopyStatus.Available),
                IsDeleted = m.IsDeleted,
                CreatedOn = m.CreatedOn,
            };
        }).ToList();
    }

    public async Task<ServiceResult> CreateMediaAsync(MediaFormInputModel model)
    {
        if (model == null)
        {
            return ServiceResult.Failure("Invalid media payload.");
        }

        string? validationError = ValidateSubtypeFields(model.MediaType, model);
        if (validationError != null)
        {
            return ServiceResult.Failure(validationError);
        }

        MediaItem entity = model.MediaType switch
        {
            EntityValidationConstants.MediaItem.PrintDiscriminatorValue => new PrintMedia(),
            EntityValidationConstants.MediaItem.MusicDiscriminatorValue => new MusicMedia(),
            EntityValidationConstants.MediaItem.VideoDiscriminatorValue => new VideoMedia(),
            _ => throw new InvalidOperationException("Unsupported media type."),
        };

        ApplySharedFields(entity, model);
        ApplySubtypeFields(entity, model);

        await this.mediaRepository.AddAsync(entity);
        await this.mediaRepository.SaveChangesAsync();

        return ServiceResult.Success($"Created \"{entity.Title}\" successfully.");
    }

    public async Task<MediaFormInputModel?> GetMediaForEditAsync(Guid id)
    {
        if (id == Guid.Empty)
        {
            return null;
        }

        MediaItem? entity = await this.mediaRepository
            .GetAll()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (entity == null)
        {
            return null;
        }

        var model = new MediaFormInputModel
        {
            Id = entity.Id,
            MediaType = GetMediaTypeName(entity),
            Title = entity.Title,
            Creator = entity.Creator,
            Genre = entity.Genre,
            ReleaseYear = entity.ReleaseYear,
            Description = entity.Description,
            CoverImageUrl = entity.CoverImageUrl,
        };

        switch (entity)
        {
            case PrintMedia print:
                model.PrintFormat = print.PrintFormat;
                model.ISBN = print.ISBN;
                model.Publisher = print.Publisher;
                model.PageCount = print.PageCount;
                model.Edition = print.Edition;
                break;

            case MusicMedia music:
                model.MusicFormat = music.MusicFormat;
                model.RecordLabel = music.RecordLabel;
                model.TrackCount = music.TrackCount;
                model.DurationMinutes = music.DurationMinutes;
                model.CatalogNumber = music.CatalogNumber;
                break;

            case VideoMedia video:
                model.VideoFormat = video.VideoFormat;
                model.Studio = video.Studio;
                model.RuntimeMinutes = video.RuntimeMinutes;
                model.IsSeries = video.IsSeries;
                model.SeasonNumber = video.SeasonNumber;
                model.RegionCode = video.RegionCode;
                break;
        }

        return model;
    }

    public async Task<ServiceResult> EditMediaAsync(Guid id, MediaFormInputModel model)
    {
        if (id == Guid.Empty || model == null)
        {
            return ServiceResult.Failure("Invalid media identifier.");
        }

        MediaItem? entity = await this.mediaRepository
            .GetAllAttached()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (entity == null)
        {
            return ServiceResult.Failure("The requested media item was not found.");
        }

        // Enforce the persisted TPH CLR type rather than trusting a posted MediaType discriminator.
        string actualMediaType = GetMediaTypeName(entity);
        string? validationError = ValidateSubtypeFields(actualMediaType, model);
        if (validationError != null)
        {
            return ServiceResult.Failure(validationError);
        }

        ApplySharedFields(entity, model);
        ApplySubtypeFields(entity, model);

        await this.mediaRepository.SaveChangesAsync();

        return ServiceResult.Success($"Updated \"{entity.Title}\" successfully.");
    }

    public async Task<ServiceResult> SoftDeleteMediaAsync(Guid id)
    {
        if (id == Guid.Empty)
        {
            return ServiceResult.Failure("Invalid media identifier.");
        }

        MediaItem? entity = await this.mediaRepository
            .GetAllAttached()
            .Include(m => m.PhysicalCopies)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (entity == null)
        {
            return ServiceResult.Failure("The requested media item was not found.");
        }

        if (entity.IsDeleted)
        {
            return ServiceResult.Failure($"\"{entity.Title}\" is already archived.");
        }

        bool hasInCirculationCopy = entity.PhysicalCopies.Any(pc =>
            !pc.IsDeleted &&
            (pc.Status == CopyStatus.Loaned || pc.Status == CopyStatus.Reserved));

        if (hasInCirculationCopy)
        {
            return ServiceResult.Failure(
                "Cannot archive a title while physical copies are loaned or held on waitlist.");
        }

        entity.IsDeleted = true;
        await this.mediaRepository.SaveChangesAsync();

        return ServiceResult.Success($"Archived \"{entity.Title}\".");
    }

    public async Task<ServiceResult> RestoreMediaAsync(Guid id)
    {
        if (id == Guid.Empty)
        {
            return ServiceResult.Failure("Invalid media identifier.");
        }

        MediaItem? entity = await this.mediaRepository
            .GetAllAttached()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (entity == null)
        {
            return ServiceResult.Failure("The requested media item was not found.");
        }

        if (!entity.IsDeleted)
        {
            return ServiceResult.Failure($"\"{entity.Title}\" is already active.");
        }

        entity.IsDeleted = false;
        await this.mediaRepository.SaveChangesAsync();

        return ServiceResult.Success($"Restored \"{entity.Title}\" to the active catalog.");
    }

    private static string GetMediaTypeName(MediaItem entity)
        => entity switch
        {
            PrintMedia => EntityValidationConstants.MediaItem.PrintDiscriminatorValue,
            MusicMedia => EntityValidationConstants.MediaItem.MusicDiscriminatorValue,
            VideoMedia => EntityValidationConstants.MediaItem.VideoDiscriminatorValue,
            _ => "Unknown",
        };

    private static string? ValidateSubtypeFields(string mediaType, MediaFormInputModel model)
        => mediaType switch
        {
            EntityValidationConstants.MediaItem.PrintDiscriminatorValue
                when !model.PrintFormat.HasValue || string.IsNullOrWhiteSpace(model.Publisher) || !model.PageCount.HasValue
                => "Print format, publisher, and page count are required for print media.",

            EntityValidationConstants.MediaItem.MusicDiscriminatorValue
                when !model.MusicFormat.HasValue || string.IsNullOrWhiteSpace(model.RecordLabel) || !model.TrackCount.HasValue || !model.DurationMinutes.HasValue
                => "Music format, record label, track count, and duration are required for music media.",

            EntityValidationConstants.MediaItem.VideoDiscriminatorValue
                when !model.VideoFormat.HasValue || string.IsNullOrWhiteSpace(model.Studio) || !model.RuntimeMinutes.HasValue || (model.IsSeries && !model.SeasonNumber.HasValue)
                => "Video format, studio, runtime, and season number (for series) are required for video media.",

            EntityValidationConstants.MediaItem.PrintDiscriminatorValue or
            EntityValidationConstants.MediaItem.MusicDiscriminatorValue or
            EntityValidationConstants.MediaItem.VideoDiscriminatorValue => null,

            _ => "Unsupported media type.",
        };

    private static void ApplySharedFields(MediaItem entity, MediaFormInputModel model)
    {
        entity.Title = model.Title.Trim();
        entity.Creator = model.Creator.Trim();
        entity.Genre = model.Genre.Trim();
        entity.ReleaseYear = model.ReleaseYear;
        entity.Description = model.Description.Trim();
        entity.CoverImageUrl = string.IsNullOrWhiteSpace(model.CoverImageUrl)
            ? null
            : model.CoverImageUrl.Trim();
    }

    private static void ApplySubtypeFields(MediaItem entity, MediaFormInputModel model)
    {
        switch (entity)
        {
            case PrintMedia print:
                print.PrintFormat = model.PrintFormat!.Value;
                print.ISBN = NormalizeOptional(model.ISBN);
                print.Publisher = model.Publisher!.Trim();
                print.PageCount = model.PageCount!.Value;
                print.Edition = NormalizeOptional(model.Edition);
                break;

            case MusicMedia music:
                music.MusicFormat = model.MusicFormat!.Value;
                music.RecordLabel = model.RecordLabel!.Trim();
                music.TrackCount = model.TrackCount!.Value;
                music.DurationMinutes = model.DurationMinutes!.Value;
                music.CatalogNumber = NormalizeOptional(model.CatalogNumber);
                break;

            case VideoMedia video:
                video.VideoFormat = model.VideoFormat!.Value;
                video.Studio = model.Studio!.Trim();
                video.RuntimeMinutes = model.RuntimeMinutes!.Value;
                video.IsSeries = model.IsSeries;
                video.SeasonNumber = model.IsSeries ? model.SeasonNumber : null;
                video.RegionCode = NormalizeOptional(model.RegionCode);
                break;
        }
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
