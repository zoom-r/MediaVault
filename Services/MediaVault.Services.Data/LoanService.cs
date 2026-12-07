using MediaVault.Common;
using MediaVault.Common.Enums;
using MediaVault.Data.Models;
using MediaVault.Data.Repository.Contracts;
using MediaVault.Services.Data.Interfaces;
using MediaVault.Services.Data.Models;
using MediaVault.Web.ViewModels.Loan;
using Microsoft.EntityFrameworkCore;

namespace MediaVault.Services.Data;

public class LoanService : ILoanService
{
    private readonly IRepository<Loan> loanRepository;
    private readonly IRepository<PhysicalCopy> copyRepository;
    private readonly IRepository<MediaItem> mediaRepository;
    private readonly IRepository<WaitlistEntry> waitlistRepository;

    public LoanService(
        IRepository<Loan> loanRepository,
        IRepository<PhysicalCopy> copyRepository,
        IRepository<MediaItem> mediaRepository,
        IRepository<WaitlistEntry> waitlistRepository)
    {
        this.loanRepository = loanRepository;
        this.copyRepository = copyRepository;
        this.mediaRepository = mediaRepository;
        this.waitlistRepository = waitlistRepository;
    }

    public async Task<IEnumerable<UserLoanViewModel>> GetUserLoansAsync(string userId)
    {
        var loans = await this.loanRepository
            .GetAll()
            .Where(l => l.UserId == userId)
            .Include(l => l.PhysicalCopy)
            .ThenInclude(pc => pc.MediaItem)
            .OrderBy(l => l.Status == LoanStatus.Active ||
                          l.Status == LoanStatus.Overdue ||
                          l.Status == LoanStatus.Reserved ? 0 : 1)
            .ThenByDescending(l => l.LoanDate)
            .ToListAsync();

        return loans.Select(l => new UserLoanViewModel
        {
            LoanId = l.Id,
            MediaItemId = l.PhysicalCopy.MediaItemId,
            Title = l.PhysicalCopy.MediaItem.Title,
            Creator = l.PhysicalCopy.MediaItem.Creator,
            MediaType = l.PhysicalCopy.MediaItem switch
            {
                PrintMedia => "Print",
                MusicMedia => "Music",
                VideoMedia => "Video",
                _ => "Unknown"
            },
            CoverImageUrl = l.PhysicalCopy.MediaItem.CoverImageUrl,
            InventoryNumber = l.PhysicalCopy.InventoryNumber,
            LoanDate = l.LoanDate,
            DueDate = l.DueDate,
            ReturnDate = l.ReturnDate,
            Status = l.Status
        }).ToList();
    }


    public async Task<ServiceResult> ReserveCopyAsync(Guid mediaItemId, string userId)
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

        bool alreadyBorrowingTitle = await this.HasActiveLoanForMediaAsync(mediaItemId, userId);
        if (alreadyBorrowingTitle)
        {
            return ServiceResult.Failure("You already have an active loan for this title.");
        }

        PhysicalCopy? availableCopy = await this.copyRepository
            .GetAllAttached()
            .Where(pc => !pc.IsDeleted &&
                         pc.MediaItemId == mediaItemId &&
                         pc.Status == CopyStatus.Available)
            .OrderBy(pc => pc.InventoryNumber)
            .FirstOrDefaultAsync();

        if (availableCopy == null)
        {
            return ServiceResult.Failure("No copies are currently available. Please join the waitlist instead.");
        }

        DateTime now = DateTime.UtcNow;
        availableCopy.Status = CopyStatus.Loaned;

        var loan = new Loan
        {
            PhysicalCopyId = availableCopy.Id,
            UserId = userId,
            LoanDate = now,
            DueDate = now.AddDays(EntityValidationConstants.Loan.DefaultLoanDurationDays),
            Status = LoanStatus.Active,
        };

        await this.loanRepository.AddAsync(loan);
        await this.loanRepository.SaveChangesAsync();

        return ServiceResult.Success(
            $"Copy {availableCopy.InventoryNumber} reserved! Due back by {loan.DueDate:yyyy-MM-dd}.");
    }

    public async Task<ServiceResult> ReturnLoanAsync(Guid loanId, string userId)
    {
        if (loanId == Guid.Empty || string.IsNullOrWhiteSpace(userId))
        {
            return ServiceResult.Failure("Invalid loan identifier.");
        }

        Loan? loan = await this.loanRepository
            .GetAllAttached()
            .Include(l => l.PhysicalCopy)
            .FirstOrDefaultAsync(l => l.Id == loanId);

        if (loan == null)
        {
            return ServiceResult.Failure("Loan record not found.");
        }

        // Anti-tampering ownership check: prevent returning another user's loan
        if (loan.UserId != userId)
        {
            return ServiceResult.Failure("You are not authorized to return this loan.");
        }

        if (loan.Status != LoanStatus.Active &&
            loan.Status != LoanStatus.Overdue &&
            loan.Status != LoanStatus.Reserved)
        {
            return ServiceResult.Failure("This loan has already been closed.");
        }

        DateTime now = DateTime.UtcNow;
        loan.Status = LoanStatus.Returned;
        loan.ReturnDate = now;

        // Check FIFO waitlist queue for this title
        WaitlistEntry? nextWaiter = await this.waitlistRepository
            .GetAllAttached()
            .Where(w => w.MediaItemId == loan.PhysicalCopy.MediaItemId &&
                        w.Status == WaitlistStatus.Waiting)
            .OrderBy(w => w.RequestedAt)
            .FirstOrDefaultAsync();

        if (nextWaiter != null)
        {
            nextWaiter.Status = WaitlistStatus.Notified;
            nextWaiter.NotifiedAt = now;
            nextWaiter.ExpiresAt = now.AddHours(EntityValidationConstants.WaitlistEntry.HoldWindowHours);
            loan.PhysicalCopy.Status = CopyStatus.Reserved;
        }
        else
        {
            loan.PhysicalCopy.Status = CopyStatus.Available;
        }

        await this.loanRepository.SaveChangesAsync();

        return ServiceResult.Success(
            nextWaiter != null
                ? $"Copy {loan.PhysicalCopy.InventoryNumber} returned and held for the next member on the waitlist."
                : $"Copy {loan.PhysicalCopy.InventoryNumber} returned successfully.");
    }

    public async Task<bool> HasActiveLoanForMediaAsync(Guid mediaItemId, string userId)
    {
        return await this.loanRepository
            .GetAll()
            .AnyAsync(l =>
                l.UserId == userId &&
                l.PhysicalCopy.MediaItemId == mediaItemId &&
                (l.Status == LoanStatus.Active ||
                 l.Status == LoanStatus.Overdue ||
                 l.Status == LoanStatus.Reserved));
    }
}