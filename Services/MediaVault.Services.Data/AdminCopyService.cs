using MediaVault.Common;
using MediaVault.Common.Enums;
using MediaVault.Data.Models;
using MediaVault.Data.Repository.Contracts;
using MediaVault.Services.Data.Interfaces;
using MediaVault.Services.Data.Models;
using MediaVault.Web.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace MediaVault.Services.Data;

public class AdminCopyService : IAdminCopyService
{
    private readonly IRepository<PhysicalCopy> copyRepository;
    private readonly IRepository<MediaItem> mediaRepository;
    private readonly IRepository<Loan> loanRepository;

    public AdminCopyService(
        IRepository<PhysicalCopy> copyRepository,
        IRepository<MediaItem> mediaRepository,
        IRepository<Loan> loanRepository)
    {
        this.copyRepository = copyRepository;
        this.mediaRepository = mediaRepository;
        this.loanRepository = loanRepository;
    }

    public async Task<AdminCopyListViewModel> GetCopiesAsync(Guid? mediaItemId = null, bool includeDeleted = false)
    {
        IEnumerable<MediaSelectOptionViewModel> mediaOptions = await this.GetMediaOptionsAsync();

        IQueryable<PhysicalCopy> query = this.copyRepository
            .GetAll()
            .Include(pc => pc.MediaItem);

        if (!includeDeleted)
        {
            query = query.Where(pc => !pc.IsDeleted);
        }

        if (mediaItemId.HasValue && mediaItemId.Value != Guid.Empty)
        {
            query = query.Where(pc => pc.MediaItemId == mediaItemId.Value);
        }

        List<PhysicalCopy> copies = await query
            .OrderBy(pc => pc.IsDeleted)
            .ThenBy(pc => pc.MediaItem.Title)
            .ThenBy(pc => pc.InventoryNumber)
            .ToListAsync();

        return new AdminCopyListViewModel
        {
            SelectedMediaItemId = mediaItemId,
            IncludeDeleted = includeDeleted,
            MediaOptions = mediaOptions,
            Copies = copies.Select(pc => new AdminCopyListItemViewModel
            {
                Id = pc.Id,
                MediaItemId = pc.MediaItemId,
                MediaTitle = pc.MediaItem.Title,
                MediaType = GetMediaTypeName(pc.MediaItem),
                InventoryNumber = pc.InventoryNumber,
                Condition = pc.Condition,
                Status = pc.Status,
                ShelfLocation = pc.ShelfLocation,
                AcquiredOn = pc.AcquiredOn,
                IsDeleted = pc.IsDeleted,
            }).ToList(),
        };
    }

    public async Task<IEnumerable<MediaSelectOptionViewModel>> GetMediaOptionsAsync()
    {
        List<MediaItem> mediaItems = await this.mediaRepository
            .GetAll()
            .Where(m => !m.IsDeleted)
            .OrderBy(m => m.Title)
            .ToListAsync();

        return mediaItems.Select(m => new MediaSelectOptionViewModel
        {
            Id = m.Id,
            DisplayText = $"{m.Title} ({GetMediaTypeName(m)}, {m.ReleaseYear})",
        }).ToList();
    }

    public async Task<ServiceResult> CreateCopyAsync(PhysicalCopyInputModel model)
    {
        if (model == null || model.MediaItemId == Guid.Empty || string.IsNullOrWhiteSpace(model.InventoryNumber))
        {
            return ServiceResult.Failure("Valid media item and inventory number are required.");
        }

        bool mediaExists = await this.mediaRepository
            .GetAll()
            .AnyAsync(m => !m.IsDeleted && m.Id == model.MediaItemId);

        if (!mediaExists)
        {
            return ServiceResult.Failure("The selected media item does not exist or is archived.");
        }

        string normalizedInventory = model.InventoryNumber.Trim();
        bool duplicateExists = await this.copyRepository
            .GetAll()
            .AnyAsync(pc => pc.InventoryNumber.ToLower() == normalizedInventory.ToLower());

        if (duplicateExists)
        {
            return ServiceResult.Failure($"Inventory number \"{normalizedInventory}\" is already in use.");
        }

        var copy = new PhysicalCopy
        {
            MediaItemId = model.MediaItemId,
            InventoryNumber = normalizedInventory,
            Condition = model.Condition,
            Status = model.Status,
            ShelfLocation = NormalizeOptional(model.ShelfLocation),
            Notes = NormalizeOptional(model.Notes),
            AcquiredOn = DateTime.UtcNow,
            IsDeleted = false,
        };

        await this.copyRepository.AddAsync(copy);
        await this.copyRepository.SaveChangesAsync();

        return ServiceResult.Success($"Created physical copy \"{copy.InventoryNumber}\".");
    }

    public async Task<PhysicalCopyInputModel?> GetCopyForEditAsync(Guid id)
    {
        if (id == Guid.Empty)
        {
            return null;
        }

        PhysicalCopy? copy = await this.copyRepository
            .GetAll()
            .FirstOrDefaultAsync(pc => pc.Id == id);

        if (copy == null)
        {
            return null;
        }

        IEnumerable<MediaSelectOptionViewModel> mediaOptions = await this.GetMediaOptionsAsync();

        return new PhysicalCopyInputModel
        {
            Id = copy.Id,
            MediaItemId = copy.MediaItemId,
            InventoryNumber = copy.InventoryNumber,
            Condition = copy.Condition,
            Status = copy.Status,
            ShelfLocation = copy.ShelfLocation,
            Notes = copy.Notes,
            MediaOptions = mediaOptions,
        };
    }

    public async Task<ServiceResult> EditCopyAsync(Guid id, PhysicalCopyInputModel model)
    {
        if (id == Guid.Empty || model == null || model.MediaItemId == Guid.Empty)
        {
            return ServiceResult.Failure("Invalid physical copy payload.");
        }

        PhysicalCopy? copy = await this.copyRepository
            .GetAllAttached()
            .FirstOrDefaultAsync(pc => pc.Id == id);

        if (copy == null)
        {
            return ServiceResult.Failure("Physical copy not found.");
        }

        bool mediaExists = await this.mediaRepository
            .GetAll()
            .AnyAsync(m => !m.IsDeleted && m.Id == model.MediaItemId);

        if (!mediaExists)
        {
            return ServiceResult.Failure("The selected media item does not exist or is archived.");
        }

        string normalizedInventory = model.InventoryNumber.Trim();
        bool duplicateExists = await this.copyRepository
            .GetAll()
            .AnyAsync(pc => pc.Id != id && pc.InventoryNumber.ToLower() == normalizedInventory.ToLower());

        if (duplicateExists)
        {
            return ServiceResult.Failure($"Inventory number \"{normalizedInventory}\" is already assigned to another copy.");
        }

        bool hasActiveLoan = await this.loanRepository
            .GetAll()
            .AnyAsync(l => l.PhysicalCopyId == id &&
                           (l.Status == LoanStatus.Active ||
                            l.Status == LoanStatus.Overdue ||
                            l.Status == LoanStatus.Reserved));

        if (hasActiveLoan && model.Status != CopyStatus.Loaned && model.Status != CopyStatus.Reserved)
        {
            return ServiceResult.Failure("Cannot change status while this copy has an active loan.");
        }

        copy.MediaItemId = model.MediaItemId;
        copy.InventoryNumber = normalizedInventory;
        copy.Condition = model.Condition;
        copy.Status = model.Status;
        copy.ShelfLocation = NormalizeOptional(model.ShelfLocation);
        copy.Notes = NormalizeOptional(model.Notes);

        await this.copyRepository.SaveChangesAsync();

        return ServiceResult.Success($"Updated physical copy \"{copy.InventoryNumber}\".");
    }

    public async Task<ServiceResult> SoftDeleteCopyAsync(Guid id)
    {
        if (id == Guid.Empty)
        {
            return ServiceResult.Failure("Invalid physical copy identifier.");
        }

        PhysicalCopy? copy = await this.copyRepository
            .GetAllAttached()
            .FirstOrDefaultAsync(pc => pc.Id == id);

        if (copy == null)
        {
            return ServiceResult.Failure("Physical copy not found.");
        }

        if (copy.IsDeleted)
        {
            return ServiceResult.Failure($"Copy \"{copy.InventoryNumber}\" is already archived.");
        }

        if (copy.Status == CopyStatus.Loaned || copy.Status == CopyStatus.Reserved)
        {
            return ServiceResult.Failure("Cannot archive a copy while it is currently loaned or held on waitlist.");
        }

        copy.IsDeleted = true;
        await this.copyRepository.SaveChangesAsync();

        return ServiceResult.Success($"Archived physical copy \"{copy.InventoryNumber}\".");
    }

    public async Task<ServiceResult> RestoreCopyAsync(Guid id)
    {
        if (id == Guid.Empty)
        {
            return ServiceResult.Failure("Invalid physical copy identifier.");
        }

        PhysicalCopy? copy = await this.copyRepository
            .GetAllAttached()
            .FirstOrDefaultAsync(pc => pc.Id == id);

        if (copy == null)
        {
            return ServiceResult.Failure("Physical copy not found.");
        }

        if (!copy.IsDeleted)
        {
            return ServiceResult.Failure($"Copy \"{copy.InventoryNumber}\" is already active.");
        }

        copy.IsDeleted = false;
        await this.copyRepository.SaveChangesAsync();

        return ServiceResult.Success($"Restored physical copy \"{copy.InventoryNumber}\".");
    }

    private static string GetMediaTypeName(MediaItem entity)
        => entity switch
        {
            PrintMedia => EntityValidationConstants.MediaItem.PrintDiscriminatorValue,
            MusicMedia => EntityValidationConstants.MediaItem.MusicDiscriminatorValue,
            VideoMedia => EntityValidationConstants.MediaItem.VideoDiscriminatorValue,
            _ => "Unknown",
        };

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
