using MediaVault.Common;
using MediaVault.Common.Enums;
using MediaVault.Data.Models;
using MediaVault.Data.Repository.Contracts;
using MediaVault.Services.Data.Interfaces;
using MediaVault.Services.Data.Models;
using MediaVault.Web.ViewModels.Waitlist;
using Microsoft.EntityFrameworkCore;

namespace MediaVault.Services.Data;

public class WaitlistService : IWaitlistService
{
    private readonly IRepository<WaitlistEntry> waitlistRepository;
    private readonly IRepository<MediaItem> mediaRepository;
    private readonly IRepository<PhysicalCopy> copyRepository;
    private readonly IRepository<Loan> loanRepository;

    public WaitlistService(
        IRepository<WaitlistEntry> waitlistRepository,
        IRepository<MediaItem> mediaRepository,
        IRepository<PhysicalCopy> copyRepository,
        IRepository<Loan> loanRepository)
    {
        this.waitlistRepository = waitlistRepository;
        this.mediaRepository = mediaRepository;
        this.copyRepository = copyRepository;
        this.loanRepository = loanRepository;
    }

    public async Task<IEnumerable<UserWaitlistEntryViewModel>> GetUserWaitlistAsync(string userId)
    {
        var userEntries = await this.waitlistRepository
            .GetAll()
            .Where(w => w.UserId == userId)
            .Include(w => w.MediaItem)
            .OrderBy(w => w.Status == WaitlistStatus.Notified || w.Status == WaitlistStatus.Waiting ? 0 : 1)
            .ThenByDescending(w => w.RequestedAt)
            .ToListAsync();

        var relevantMediaIds = userEntries
            .Where(w => w.Status == WaitlistStatus.Waiting)
            .Select(w => w.MediaItemId)
            .Distinct()
            .ToList();

        var waitingEntries = relevantMediaIds.Count > 0
            ? await this.waitlistRepository
                .GetAll()
                .Where(w => relevantMediaIds.Contains(w.MediaItemId) && w.Status == WaitlistStatus.Waiting)
                .Select(w => new { w.MediaItemId, w.RequestedAt })
                .ToListAsync()
            : [];

        var waitingByMedia = waitingEntries
            .GroupBy(w => w.MediaItemId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.RequestedAt).ToList());

        return userEntries.Select(entry =>
        {
            int? queuePosition = null;

            if (entry.Status == WaitlistStatus.Waiting &&
                waitingByMedia.TryGetValue(entry.MediaItemId, out var requestedTimes))
            {
                queuePosition = requestedTimes.Count(t => t <= entry.RequestedAt);
            }

            return new UserWaitlistEntryViewModel
            {
                WaitlistEntryId = entry.Id,
                MediaItemId = entry.MediaItemId,
                Title = entry.MediaItem.Title,
                Creator = entry.MediaItem.Creator,
                MediaType = entry.MediaItem switch
                {
                    PrintMedia => "Print",
                    MusicMedia => "Music",
                    VideoMedia => "Video",
                    _ => "Unknown"
                },
                CoverImageUrl = entry.MediaItem.CoverImageUrl,
                RequestedAt = entry.RequestedAt,
                Status = entry.Status,
                QueuePosition = queuePosition,
                NotifiedAt = entry.NotifiedAt,
                ExpiresAt = entry.ExpiresAt
            };
        }).ToList();
    }

    public async Task<ServiceResult> JoinWaitlistAsync(Guid mediaItemId, string userId)
    {
        if (mediaItemId == Guid.Empty || string.IsNullOrWhiteSpace(userId))
        {
            return ServiceResult.Failure("Invalid media item or user.");
        }

        bool mediaExists = await this.mediaRepository
            .GetAll()
            .AnyAsync(m => !m.IsDeleted && m.Id == mediaItemId);

        if (!mediaExists)
        {
            return ServiceResult.Failure("The requested media item was not found.");
        }

        bool hasAvailableCopy = await this.copyRepository
            .GetAll()
            .AnyAsync(pc => !pc.IsDeleted &&
                            pc.MediaItemId == mediaItemId &&
                            pc.Status == CopyStatus.Available);

        if (hasAvailableCopy)
        {
            return ServiceResult.Failure("Copies are currently available — you can borrow one directly without waiting.");
        }

        bool alreadyBorrowing = await this.loanRepository
            .GetAll()
            .AnyAsync(l => l.UserId == userId &&
                           l.PhysicalCopy.MediaItemId == mediaItemId &&
                           (l.Status == LoanStatus.Active ||
                            l.Status == LoanStatus.Overdue ||
                            l.Status == LoanStatus.Reserved));

        if (alreadyBorrowing)
        {
            return ServiceResult.Failure("You already have an active loan for this title.");
        }

        bool alreadyQueued = await this.IsUserOnWaitlistAsync(mediaItemId, userId);
        if (alreadyQueued)
        {
            return ServiceResult.Failure("You are already on the waitlist for this title.");
        }

        var entry = new WaitlistEntry
        {
            MediaItemId = mediaItemId,
            UserId = userId,
            RequestedAt = DateTime.UtcNow,
            Status = WaitlistStatus.Waiting,
        };

        await this.waitlistRepository.AddAsync(entry);
        await this.waitlistRepository.SaveChangesAsync();

        return ServiceResult.Success("Added to waitlist! We will hold the next returned copy for you.");
    }

    public async Task<ServiceResult> LeaveWaitlistAsync(Guid waitlistEntryId, string userId)
    {
        if (waitlistEntryId == Guid.Empty || string.IsNullOrWhiteSpace(userId))
        {
            return ServiceResult.Failure("Invalid waitlist entry.");
        }

        var entry = await this.waitlistRepository
            .GetAllAttached()
            .FirstOrDefaultAsync(w => w.Id == waitlistEntryId);

        if (entry is null || entry.UserId != userId)
        {
            return ServiceResult.Failure("Waitlist entry not found.");
        }

        if (entry.Status != WaitlistStatus.Waiting && entry.Status != WaitlistStatus.Notified)
        {
            return ServiceResult.Failure("This waitlist entry is no longer active.");
        }

        bool wasNotified = entry.Status == WaitlistStatus.Notified;
        entry.Status = WaitlistStatus.Cancelled;

        if (wasNotified)
        {
            var reservedCopy = await this.copyRepository
                .GetAllAttached()
                .Where(c => !c.IsDeleted &&
                            c.MediaItemId == entry.MediaItemId &&
                            c.Status == CopyStatus.Reserved)
                .OrderBy(c => c.InventoryNumber)
                .FirstOrDefaultAsync();

            var nextWaiter = await this.waitlistRepository
                .GetAllAttached()
                .Where(w =>
                    w.MediaItemId == entry.MediaItemId &&
                    w.Status == WaitlistStatus.Waiting)
                .OrderBy(w => w.RequestedAt)
                .FirstOrDefaultAsync();

            if (nextWaiter is not null)
            {
                var now = DateTime.UtcNow;
                nextWaiter.Status = WaitlistStatus.Notified;
                nextWaiter.NotifiedAt = now;
                nextWaiter.ExpiresAt = now.AddHours(EntityValidationConstants.WaitlistEntry.HoldWindowHours);

                if (reservedCopy is not null)
                {
                    reservedCopy.Status = CopyStatus.Reserved;
                }
            }
            else if (reservedCopy is not null)
            {
                reservedCopy.Status = CopyStatus.Available;
            }
        }

        await this.waitlistRepository.SaveChangesAsync();

        return ServiceResult.Success("Left the waitlist.");
    }


    public async Task<ServiceResult> ClaimNotifiedWaitlistAsync(Guid waitlistEntryId, string userId)
    {
        if (waitlistEntryId == Guid.Empty || string.IsNullOrWhiteSpace(userId))
        {
            return ServiceResult.Failure("Invalid waitlist entry.");
        }

        WaitlistEntry? entry = await this.waitlistRepository
            .GetAllAttached()
            .FirstOrDefaultAsync(w => w.Id == waitlistEntryId);

        if (entry == null)
        {
            return ServiceResult.Failure("Waitlist entry not found.");
        }

        if (entry.UserId != userId)
        {
            return ServiceResult.Failure("You are not authorized to claim this waitlist hold.");
        }

        if (entry.Status != WaitlistStatus.Notified)
        {
            return ServiceResult.Failure("This waitlist entry is not ready to be claimed.");
        }

        DateTime now = DateTime.UtcNow;
        if (entry.ExpiresAt.HasValue && entry.ExpiresAt.Value < now)
        {
            entry.Status = WaitlistStatus.Expired;
            await this.waitlistRepository.SaveChangesAsync();
            return ServiceResult.Failure("Your 48-hour hold window has expired.");
        }

        int activeLoansCount = await this.loanRepository
            .GetAll()
            .CountAsync(l => l.UserId == userId &&
                             (l.Status == LoanStatus.Active ||
                              l.Status == LoanStatus.Overdue ||
                              l.Status == LoanStatus.Reserved));

        if (activeLoansCount >= EntityValidationConstants.Loan.MaxActiveLoansPerUser)
        {
            return ServiceResult.Failure(
                $"You have reached the maximum limit of {EntityValidationConstants.Loan.MaxActiveLoansPerUser} active loans.");
        }

        PhysicalCopy? reservedCopy = await this.copyRepository
            .GetAllAttached()
            .Where(pc => !pc.IsDeleted &&
                         pc.MediaItemId == entry.MediaItemId &&
                         pc.Status == CopyStatus.Reserved)
            .OrderBy(pc => pc.InventoryNumber)
            .FirstOrDefaultAsync();

        if (reservedCopy == null)
        {
            return ServiceResult.Failure("No held copy was found for this title.");
        }

        reservedCopy.Status = CopyStatus.Loaned;
        entry.Status = WaitlistStatus.Fulfilled;

        var loan = new Loan
        {
            PhysicalCopyId = reservedCopy.Id,
            UserId = userId,
            LoanDate = now,
            DueDate = now.AddDays(EntityValidationConstants.Loan.DefaultLoanDurationDays),
            Status = LoanStatus.Active,
        };

        await this.loanRepository.AddAsync(loan);
        await this.waitlistRepository.SaveChangesAsync();

        return ServiceResult.Success(
            $"Hold claimed! Copy {reservedCopy.InventoryNumber} is now loaned to you until {loan.DueDate:yyyy-MM-dd}.");
    }

    public async Task<bool> IsUserOnWaitlistAsync(Guid mediaItemId, string userId)
    {
        return await this.waitlistRepository
            .GetAll()
            .AnyAsync(w =>
                w.MediaItemId == mediaItemId &&
                w.UserId == userId &&
                (w.Status == WaitlistStatus.Waiting || w.Status == WaitlistStatus.Notified));
    }
}