using MediaVault.Common;
using MediaVault.Common.Enums;
using MediaVault.Data;
using MediaVault.Data.Models;
using MediaVault.Services.Data;
using MediaVault.Services.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace MediaVault.Services.Tests;

[TestFixture]
public class WaitlistServiceTests
{
    private ApplicationDbContext dbContext = null!;
    private WaitlistService waitlistService = null!;

    [SetUp]
    public void SetUp()
    {
        this.dbContext = TestDbFactory.CreateContext();
        this.waitlistService = new WaitlistService(
            TestDbFactory.CreateRepository<WaitlistEntry>(this.dbContext),
            TestDbFactory.CreateRepository<MediaItem>(this.dbContext),
            TestDbFactory.CreateRepository<PhysicalCopy>(this.dbContext),
            TestDbFactory.CreateRepository<Loan>(this.dbContext));
    }

    [TearDown]
    public void TearDown()
    {
        this.dbContext.Dispose();
    }

    [Test]
    public async Task GetUserWaitlistAsync_ComputesQueuePositionAndMapsAllProperties()
    {
        var media1 = TestDbFactory.CreatePrintMedia(title: "Berserk");
        var media2 = TestDbFactory.CreateVideoMedia(title: "Matrix");
        var now = DateTime.UtcNow;

        var firstInQueue = new WaitlistEntry
        {
            Id = Guid.NewGuid(),
            MediaItemId = media1.Id,
            UserId = "other-user",
            RequestedAt = now.AddHours(-3),
            Status = WaitlistStatus.Waiting,
        };
        var userWaiting = new WaitlistEntry
        {
            Id = Guid.NewGuid(),
            MediaItemId = media1.Id,
            UserId = "target-user",
            RequestedAt = now.AddHours(-2),
            Status = WaitlistStatus.Waiting,
        };
        var userCancelled = new WaitlistEntry
        {
            Id = Guid.NewGuid(),
            MediaItemId = media2.Id,
            UserId = "target-user",
            RequestedAt = now.AddHours(-1),
            Status = WaitlistStatus.Cancelled,
        };

        await this.dbContext.MediaItems.AddRangeAsync(media1, media2);
        await this.dbContext.WaitlistEntries.AddRangeAsync(firstInQueue, userWaiting, userCancelled);
        await this.dbContext.SaveChangesAsync();

        var entries = (await this.waitlistService.GetUserWaitlistAsync("target-user")).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(entries, Has.Count.EqualTo(2));
            Assert.That(entries[0].WaitlistEntryId, Is.EqualTo(userWaiting.Id));
            Assert.That(entries[0].Title, Is.EqualTo("Berserk"));
            Assert.That(entries[0].MediaType, Is.EqualTo("Print"));
            Assert.That(entries[0].Status, Is.EqualTo(WaitlistStatus.Waiting));
            Assert.That(entries[0].QueuePosition, Is.EqualTo(2));
            Assert.That(entries[0].CanLeave, Is.True);

            Assert.That(entries[1].WaitlistEntryId, Is.EqualTo(userCancelled.Id));
            Assert.That(entries[1].MediaType, Is.EqualTo("Video"));
            Assert.That(entries[1].QueuePosition, Is.Null);
            Assert.That(entries[1].CanLeave, Is.False);
        });
    }

    [Test]
    public async Task JoinWaitlistAsync_WhenUnavailable_CreatesWaitingEntry()
    {
        var media = TestDbFactory.CreatePrintMedia();
        var loanedCopy = TestDbFactory.CreateCopy(media.Id, "MV-001", CopyStatus.Loaned);

        await this.dbContext.MediaItems.AddAsync(media);
        await this.dbContext.PhysicalCopies.AddAsync(loanedCopy);
        await this.dbContext.SaveChangesAsync();

        var result = await this.waitlistService.JoinWaitlistAsync(media.Id, "user-1");

        var saved = await this.dbContext.WaitlistEntries.FirstOrDefaultAsync();
        Assert.Multiple(() =>
        {
            Assert.That(result.Succeeded, Is.True);
            Assert.That(saved, Is.Not.Null);
            Assert.That(saved!.Status, Is.EqualTo(WaitlistStatus.Waiting));
            Assert.That(saved.UserId, Is.EqualTo("user-1"));
        });
    }

    [Test]
    public async Task JoinWaitlistAsync_ReturnsFailure_ForInvalidMissingAvailableBorrowingOrDuplicate()
    {
        var deleted = TestDbFactory.CreatePrintMedia(isDeleted: true);
        var available = TestDbFactory.CreatePrintMedia(title: "Available");
        var borrowing = TestDbFactory.CreateMusicMedia(title: "Borrowing");
        var alreadyQueued = TestDbFactory.CreateVideoMedia(title: "Queued");

        var availableCopy = TestDbFactory.CreateCopy(available.Id, "MV-AV", CopyStatus.Available);
        var borrowingCopy = TestDbFactory.CreateCopy(borrowing.Id, "MV-BR", CopyStatus.Loaned);
        var queuedCopy = TestDbFactory.CreateCopy(alreadyQueued.Id, "MV-QU", CopyStatus.Loaned);

        await this.dbContext.MediaItems.AddRangeAsync(deleted, available, borrowing, alreadyQueued);
        await this.dbContext.PhysicalCopies.AddRangeAsync(availableCopy, borrowingCopy, queuedCopy);
        await this.dbContext.Loans.AddAsync(new Loan
        {
            PhysicalCopyId = borrowingCopy.Id,
            UserId = "user-1",
            LoanDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(14),
            Status = LoanStatus.Active,
        });
        await this.dbContext.WaitlistEntries.AddAsync(new WaitlistEntry
        {
            MediaItemId = alreadyQueued.Id,
            UserId = "user-1",
            RequestedAt = DateTime.UtcNow,
            Status = WaitlistStatus.Waiting,
        });
        await this.dbContext.SaveChangesAsync();

        var invalidResult = await this.waitlistService.JoinWaitlistAsync(Guid.Empty, "user-1");
        var deletedResult = await this.waitlistService.JoinWaitlistAsync(deleted.Id, "user-1");
        var availableResult = await this.waitlistService.JoinWaitlistAsync(available.Id, "user-1");
        var borrowingResult = await this.waitlistService.JoinWaitlistAsync(borrowing.Id, "user-1");
        var duplicateResult = await this.waitlistService.JoinWaitlistAsync(alreadyQueued.Id, "user-1");

        Assert.Multiple(() =>
        {
            Assert.That(invalidResult.Succeeded, Is.False);
            Assert.That(deletedResult.Succeeded, Is.False);
            Assert.That(availableResult.Succeeded, Is.False);
            Assert.That(borrowingResult.Succeeded, Is.False);
            Assert.That(duplicateResult.Succeeded, Is.False);
        });
    }

    [Test]
    public async Task LeaveWaitlistAsync_CancelsWaitingEntry()
    {
        var media = TestDbFactory.CreatePrintMedia();
        var entry = new WaitlistEntry
        {
            Id = Guid.NewGuid(),
            MediaItemId = media.Id,
            UserId = "user-1",
            RequestedAt = DateTime.UtcNow,
            Status = WaitlistStatus.Waiting,
        };

        await this.dbContext.MediaItems.AddAsync(media);
        await this.dbContext.WaitlistEntries.AddAsync(entry);
        await this.dbContext.SaveChangesAsync();

        var result = await this.waitlistService.LeaveWaitlistAsync(entry.Id, "user-1");

        Assert.Multiple(() =>
        {
            Assert.That(result.Succeeded, Is.True);
            Assert.That(entry.Status, Is.EqualTo(WaitlistStatus.Cancelled));
        });
    }

    [Test]
    public async Task LeaveWaitlistAsync_WhenNotifiedWithNextWaiter_PromotesNextAndKeepsCopyReserved()
    {
        var media = TestDbFactory.CreateMusicMedia();
        var reservedCopy = TestDbFactory.CreateCopy(media.Id, "MV-001", CopyStatus.Reserved);
        var notifiedEntry = new WaitlistEntry
        {
            Id = Guid.NewGuid(),
            MediaItemId = media.Id,
            UserId = "user-1",
            RequestedAt = DateTime.UtcNow.AddHours(-4),
            NotifiedAt = DateTime.UtcNow.AddHours(-1),
            ExpiresAt = DateTime.UtcNow.AddHours(47),
            Status = WaitlistStatus.Notified,
        };
        var nextWaiter = new WaitlistEntry
        {
            Id = Guid.NewGuid(),
            MediaItemId = media.Id,
            UserId = "user-2",
            RequestedAt = DateTime.UtcNow.AddHours(-2),
            Status = WaitlistStatus.Waiting,
        };

        await this.dbContext.MediaItems.AddAsync(media);
        await this.dbContext.PhysicalCopies.AddAsync(reservedCopy);
        await this.dbContext.WaitlistEntries.AddRangeAsync(notifiedEntry, nextWaiter);
        await this.dbContext.SaveChangesAsync();

        var result = await this.waitlistService.LeaveWaitlistAsync(notifiedEntry.Id, "user-1");

        Assert.Multiple(() =>
        {
            Assert.That(result.Succeeded, Is.True);
            Assert.That(notifiedEntry.Status, Is.EqualTo(WaitlistStatus.Cancelled));
            Assert.That(nextWaiter.Status, Is.EqualTo(WaitlistStatus.Notified));
            Assert.That(nextWaiter.ExpiresAt, Is.Not.Null);
            Assert.That(reservedCopy.Status, Is.EqualTo(CopyStatus.Reserved));
        });
    }

    [Test]
    public async Task LeaveWaitlistAsync_WhenNotifiedWithEmptyQueue_ReleasesCopyToAvailable()
    {
        var media = TestDbFactory.CreateMusicMedia();
        var reservedCopy = TestDbFactory.CreateCopy(media.Id, "MV-001", CopyStatus.Reserved);
        var notifiedEntry = new WaitlistEntry
        {
            Id = Guid.NewGuid(),
            MediaItemId = media.Id,
            UserId = "user-1",
            RequestedAt = DateTime.UtcNow.AddHours(-2),
            NotifiedAt = DateTime.UtcNow.AddHours(-1),
            ExpiresAt = DateTime.UtcNow.AddHours(47),
            Status = WaitlistStatus.Notified,
        };

        await this.dbContext.MediaItems.AddAsync(media);
        await this.dbContext.PhysicalCopies.AddAsync(reservedCopy);
        await this.dbContext.WaitlistEntries.AddAsync(notifiedEntry);
        await this.dbContext.SaveChangesAsync();

        var result = await this.waitlistService.LeaveWaitlistAsync(notifiedEntry.Id, "user-1");

        Assert.Multiple(() =>
        {
            Assert.That(result.Succeeded, Is.True);
            Assert.That(notifiedEntry.Status, Is.EqualTo(WaitlistStatus.Cancelled));
            Assert.That(reservedCopy.Status, Is.EqualTo(CopyStatus.Available));
        });
    }

    [Test]
    public async Task LeaveWaitlistAsync_ReturnsFailure_WhenInvalidUnauthorizedOrClosed()
    {
        var media = TestDbFactory.CreatePrintMedia();
        var fulfilled = new WaitlistEntry
        {
            Id = Guid.NewGuid(),
            MediaItemId = media.Id,
            UserId = "user-1",
            RequestedAt = DateTime.UtcNow,
            Status = WaitlistStatus.Fulfilled,
        };

        await this.dbContext.MediaItems.AddAsync(media);
        await this.dbContext.WaitlistEntries.AddAsync(fulfilled);
        await this.dbContext.SaveChangesAsync();

        var invalidResult = await this.waitlistService.LeaveWaitlistAsync(Guid.Empty, "user-1");
        var wrongUserResult = await this.waitlistService.LeaveWaitlistAsync(fulfilled.Id, "user-2");
        var closedResult = await this.waitlistService.LeaveWaitlistAsync(fulfilled.Id, "user-1");

        Assert.Multiple(() =>
        {
            Assert.That(invalidResult.Succeeded, Is.False);
            Assert.That(wrongUserResult.Succeeded, Is.False);
            Assert.That(closedResult.Succeeded, Is.False);
        });
    }

    [Test]
    public async Task ClaimNotifiedWaitlistAsync_WhenValid_MarksFulfilledCreatesLoanAndLoansCopy()
    {
        var media = TestDbFactory.CreateVideoMedia();
        var reservedCopy = TestDbFactory.CreateCopy(media.Id, "MV-VID-1", CopyStatus.Reserved);
        var entry = new WaitlistEntry
        {
            Id = Guid.NewGuid(),
            MediaItemId = media.Id,
            UserId = "user-1",
            RequestedAt = DateTime.UtcNow.AddDays(-1),
            NotifiedAt = DateTime.UtcNow.AddHours(-2),
            ExpiresAt = DateTime.UtcNow.AddHours(46),
            Status = WaitlistStatus.Notified,
        };

        await this.dbContext.MediaItems.AddAsync(media);
        await this.dbContext.PhysicalCopies.AddAsync(reservedCopy);
        await this.dbContext.WaitlistEntries.AddAsync(entry);
        await this.dbContext.SaveChangesAsync();

        var result = await this.waitlistService.ClaimNotifiedWaitlistAsync(entry.Id, "user-1");

        var loan = await this.dbContext.Loans.FirstOrDefaultAsync();
        Assert.Multiple(() =>
        {
            Assert.That(result.Succeeded, Is.True);
            Assert.That(entry.Status, Is.EqualTo(WaitlistStatus.Fulfilled));
            Assert.That(reservedCopy.Status, Is.EqualTo(CopyStatus.Loaned));
            Assert.That(loan, Is.Not.Null);
            Assert.That(loan!.PhysicalCopyId, Is.EqualTo(reservedCopy.Id));
            Assert.That(loan.Status, Is.EqualTo(LoanStatus.Active));
        });
    }

    [Test]
    public async Task ClaimNotifiedWaitlistAsync_WhenExpired_MarksEntryExpiredAndReturnsFailure()
    {
        var media = TestDbFactory.CreateVideoMedia();
        var reservedCopy = TestDbFactory.CreateCopy(media.Id, "MV-VID-1", CopyStatus.Reserved);
        var expiredEntry = new WaitlistEntry
        {
            Id = Guid.NewGuid(),
            MediaItemId = media.Id,
            UserId = "user-1",
            RequestedAt = DateTime.UtcNow.AddDays(-4),
            NotifiedAt = DateTime.UtcNow.AddDays(-3),
            ExpiresAt = DateTime.UtcNow.AddHours(-1),
            Status = WaitlistStatus.Notified,
        };

        await this.dbContext.MediaItems.AddAsync(media);
        await this.dbContext.PhysicalCopies.AddAsync(reservedCopy);
        await this.dbContext.WaitlistEntries.AddAsync(expiredEntry);
        await this.dbContext.SaveChangesAsync();

        var result = await this.waitlistService.ClaimNotifiedWaitlistAsync(expiredEntry.Id, "user-1");

        Assert.Multiple(() =>
        {
            Assert.That(result.Succeeded, Is.False);
            Assert.That(result.Message, Does.Contain("expired"));
            Assert.That(expiredEntry.Status, Is.EqualTo(WaitlistStatus.Expired));
        });
    }

    [Test]
    public async Task ClaimNotifiedWaitlistAsync_ReturnsFailure_ForGuards()
    {
        var media = TestDbFactory.CreatePrintMedia();
        var waitingEntry = new WaitlistEntry
        {
            Id = Guid.NewGuid(),
            MediaItemId = media.Id,
            UserId = "user-1",
            RequestedAt = DateTime.UtcNow,
            Status = WaitlistStatus.Waiting,
        };
        var missingCopyEntry = new WaitlistEntry
        {
            Id = Guid.NewGuid(),
            MediaItemId = media.Id,
            UserId = "user-2",
            RequestedAt = DateTime.UtcNow,
            NotifiedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddHours(24),
            Status = WaitlistStatus.Notified,
        };

        await this.dbContext.MediaItems.AddAsync(media);
        await this.dbContext.WaitlistEntries.AddRangeAsync(waitingEntry, missingCopyEntry);
        await this.dbContext.SaveChangesAsync();

        var invalidResult = await this.waitlistService.ClaimNotifiedWaitlistAsync(Guid.Empty, "user-1");
        var missingResult = await this.waitlistService.ClaimNotifiedWaitlistAsync(Guid.NewGuid(), "user-1");
        var wrongUserResult = await this.waitlistService.ClaimNotifiedWaitlistAsync(waitingEntry.Id, "user-99");
        var notNotifiedResult = await this.waitlistService.ClaimNotifiedWaitlistAsync(waitingEntry.Id, "user-1");
        var noCopyResult = await this.waitlistService.ClaimNotifiedWaitlistAsync(missingCopyEntry.Id, "user-2");

        Assert.Multiple(() =>
        {
            Assert.That(invalidResult.Succeeded, Is.False);
            Assert.That(missingResult.Succeeded, Is.False);
            Assert.That(wrongUserResult.Succeeded, Is.False);
            Assert.That(notNotifiedResult.Succeeded, Is.False);
            Assert.That(noCopyResult.Succeeded, Is.False);
        });
    }

    [Test]
    public async Task IsUserOnWaitlistAsync_ReturnsTrueOnlyForWaitingOrNotified()
    {
        var media = TestDbFactory.CreatePrintMedia();
        await this.dbContext.MediaItems.AddAsync(media);
        await this.dbContext.WaitlistEntries.AddRangeAsync(
            new WaitlistEntry
            {
                MediaItemId = media.Id,
                UserId = "notified-user",
                RequestedAt = DateTime.UtcNow,
                Status = WaitlistStatus.Notified,
            },
            new WaitlistEntry
            {
                MediaItemId = media.Id,
                UserId = "expired-user",
                RequestedAt = DateTime.UtcNow,
                Status = WaitlistStatus.Expired,
            });
        await this.dbContext.SaveChangesAsync();

        bool isNotifiedQueued = await this.waitlistService.IsUserOnWaitlistAsync(media.Id, "notified-user");
        bool isExpiredQueued = await this.waitlistService.IsUserOnWaitlistAsync(media.Id, "expired-user");

        Assert.Multiple(() =>
        {
            Assert.That(isNotifiedQueued, Is.True);
            Assert.That(isExpiredQueued, Is.False);
        });
    }
}
