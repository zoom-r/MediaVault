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
public class LoanServiceTests
{
    private ApplicationDbContext dbContext = null!;
    private LoanService loanService = null!;

    [SetUp]
    public void SetUp()
    {
        this.dbContext = TestDbFactory.CreateContext();
        this.loanService = new LoanService(
            TestDbFactory.CreateRepository<Loan>(this.dbContext),
            TestDbFactory.CreateRepository<PhysicalCopy>(this.dbContext),
            TestDbFactory.CreateRepository<MediaItem>(this.dbContext),
            TestDbFactory.CreateRepository<WaitlistEntry>(this.dbContext));
    }

    [TearDown]
    public void TearDown()
    {
        this.dbContext.Dispose();
    }

    [Test]
    public async Task GetUserLoansAsync_ReturnsUserLoansOrderedActiveFirstWithMappedProperties()
    {
        var print = TestDbFactory.CreatePrintMedia(title: "Dune");
        var music = TestDbFactory.CreateMusicMedia(title: "OK Computer");
        var copy1 = TestDbFactory.CreateCopy(print.Id, "MV-001", CopyStatus.Available);
        var copy2 = TestDbFactory.CreateCopy(music.Id, "MV-002", CopyStatus.Loaned);

        var returnedLoan = new Loan
        {
            Id = Guid.NewGuid(),
            PhysicalCopyId = copy1.Id,
            UserId = "user-1",
            LoanDate = DateTime.UtcNow.AddDays(-1),
            DueDate = DateTime.UtcNow.AddDays(13),
            ReturnDate = DateTime.UtcNow,
            Status = LoanStatus.Returned,
        };
        var reservedLoan = new Loan
        {
            Id = Guid.NewGuid(),
            PhysicalCopyId = copy2.Id,
            UserId = "user-1",
            LoanDate = DateTime.UtcNow.AddDays(-10),
            DueDate = DateTime.UtcNow.AddDays(4),
            Status = LoanStatus.Reserved,
        };
        var otherUserLoan = new Loan
        {
            Id = Guid.NewGuid(),
            PhysicalCopyId = copy1.Id,
            UserId = "user-2",
            LoanDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(14),
            Status = LoanStatus.Active,
        };

        await this.dbContext.MediaItems.AddRangeAsync(print, music);
        await this.dbContext.PhysicalCopies.AddRangeAsync(copy1, copy2);
        await this.dbContext.Loans.AddRangeAsync(returnedLoan, reservedLoan, otherUserLoan);
        await this.dbContext.SaveChangesAsync();

        var result = (await this.loanService.GetUserLoansAsync("user-1")).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(result, Has.Count.EqualTo(2));
            Assert.That(result[0].LoanId, Is.EqualTo(reservedLoan.Id));
            Assert.That(result[0].Title, Is.EqualTo("OK Computer"));
            Assert.That(result[0].MediaType, Is.EqualTo("Music"));
            Assert.That(result[0].InventoryNumber, Is.EqualTo("MV-002"));
            Assert.That(result[0].Status, Is.EqualTo(LoanStatus.Reserved));
            Assert.That(result[0].CanReturn, Is.True);

            Assert.That(result[1].LoanId, Is.EqualTo(returnedLoan.Id));
            Assert.That(result[1].MediaType, Is.EqualTo("Print"));
            Assert.That(result[1].CanReturn, Is.False);
        });
    }

    [Test]
    public async Task ReserveCopyAsync_WhenAvailable_CreatesActiveLoanAndMarksLowestInventoryCopyLoaned()
    {
        var media = TestDbFactory.CreatePrintMedia();
        var copyB = TestDbFactory.CreateCopy(media.Id, "MV-002", CopyStatus.Available);
        var copyA = TestDbFactory.CreateCopy(media.Id, "MV-001", CopyStatus.Available);

        await this.dbContext.MediaItems.AddAsync(media);
        await this.dbContext.PhysicalCopies.AddRangeAsync(copyB, copyA);
        await this.dbContext.SaveChangesAsync();

        var result = await this.loanService.ReserveCopyAsync(media.Id, "user-1");

        var savedLoan = await this.dbContext.Loans.FirstOrDefaultAsync();
        Assert.Multiple(() =>
        {
            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Message, Does.Contain("MV-001"));
            Assert.That(savedLoan, Is.Not.Null);
            Assert.That(savedLoan!.PhysicalCopyId, Is.EqualTo(copyA.Id));
            Assert.That(savedLoan.Status, Is.EqualTo(LoanStatus.Active));
            Assert.That(
                (savedLoan.DueDate - savedLoan.LoanDate).TotalDays,
                Is.EqualTo(EntityValidationConstants.Loan.DefaultLoanDurationDays).Within(0.01));
            Assert.That(copyA.Status, Is.EqualTo(CopyStatus.Loaned));
            Assert.That(copyB.Status, Is.EqualTo(CopyStatus.Available));
        });
    }

    [Test]
    public async Task ReserveCopyAsync_ReturnsFailure_WhenInvalidMissingOrAtLoanLimit()
    {
        var deleted = TestDbFactory.CreatePrintMedia(isDeleted: true);
        var target = TestDbFactory.CreateVideoMedia();
        var targetCopy = TestDbFactory.CreateCopy(target.Id, "MV-TGT", CopyStatus.Available);
        await this.dbContext.MediaItems.AddRangeAsync(deleted, target);
        await this.dbContext.PhysicalCopies.AddAsync(targetCopy);

        for (int i = 0; i < EntityValidationConstants.Loan.MaxActiveLoansPerUser; i++)
        {
            var otherMedia = TestDbFactory.CreatePrintMedia(title: $"Book {i}");
            var otherCopy = TestDbFactory.CreateCopy(otherMedia.Id, $"MV-L{i}", CopyStatus.Loaned);
            await this.dbContext.MediaItems.AddAsync(otherMedia);
            await this.dbContext.PhysicalCopies.AddAsync(otherCopy);
            await this.dbContext.Loans.AddAsync(new Loan
            {
                PhysicalCopyId = otherCopy.Id,
                UserId = "user-limit",
                LoanDate = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddDays(14),
                Status = LoanStatus.Active,
            });
        }

        await this.dbContext.SaveChangesAsync();

        var invalidResult = await this.loanService.ReserveCopyAsync(Guid.Empty, "user-1");
        var deletedResult = await this.loanService.ReserveCopyAsync(deleted.Id, "user-1");
        var limitResult = await this.loanService.ReserveCopyAsync(target.Id, "user-limit");

        Assert.Multiple(() =>
        {
            Assert.That(invalidResult.Succeeded, Is.False);
            Assert.That(deletedResult.Succeeded, Is.False);
            Assert.That(limitResult.Succeeded, Is.False);
            Assert.That(limitResult.Message, Does.Contain("maximum limit"));
        });
    }

    [Test]
    public async Task ReserveCopyAsync_ReturnsFailure_WhenAlreadyBorrowingTitleOrNoCopiesAvailable()
    {
        var mediaWithExistingLoan = TestDbFactory.CreatePrintMedia(title: "Already Borrowed");
        var borrowedCopy = TestDbFactory.CreateCopy(mediaWithExistingLoan.Id, "MV-101", CopyStatus.Loaned);
        var extraCopy = TestDbFactory.CreateCopy(mediaWithExistingLoan.Id, "MV-102", CopyStatus.Available);

        var unavailableMedia = TestDbFactory.CreateMusicMedia(title: "Out Of Stock");
        var unavailableCopy = TestDbFactory.CreateCopy(unavailableMedia.Id, "MV-201", CopyStatus.Loaned);

        await this.dbContext.MediaItems.AddRangeAsync(mediaWithExistingLoan, unavailableMedia);
        await this.dbContext.PhysicalCopies.AddRangeAsync(borrowedCopy, extraCopy, unavailableCopy);
        await this.dbContext.Loans.AddAsync(new Loan
        {
            PhysicalCopyId = borrowedCopy.Id,
            UserId = "user-1",
            LoanDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(14),
            Status = LoanStatus.Active,
        });
        await this.dbContext.SaveChangesAsync();

        var duplicateResult = await this.loanService.ReserveCopyAsync(mediaWithExistingLoan.Id, "user-1");
        var unavailableResult = await this.loanService.ReserveCopyAsync(unavailableMedia.Id, "user-1");

        Assert.Multiple(() =>
        {
            Assert.That(duplicateResult.Succeeded, Is.False);
            Assert.That(duplicateResult.Message, Does.Contain("already have an active loan"));
            Assert.That(unavailableResult.Succeeded, Is.False);
            Assert.That(unavailableResult.Message, Does.Contain("waitlist"));
        });
    }

    [Test]
    public async Task ReturnLoanAsync_WithNoWaitlist_MarksReturnedAndSetsCopyAvailable()
    {
        var media = TestDbFactory.CreatePrintMedia();
        var copy = TestDbFactory.CreateCopy(media.Id, "MV-001", CopyStatus.Loaned);
        var loan = new Loan
        {
            Id = Guid.NewGuid(),
            PhysicalCopyId = copy.Id,
            UserId = "user-1",
            LoanDate = DateTime.UtcNow.AddDays(-5),
            DueDate = DateTime.UtcNow.AddDays(9),
            Status = LoanStatus.Active,
        };

        await this.dbContext.MediaItems.AddAsync(media);
        await this.dbContext.PhysicalCopies.AddAsync(copy);
        await this.dbContext.Loans.AddAsync(loan);
        await this.dbContext.SaveChangesAsync();

        var result = await this.loanService.ReturnLoanAsync(loan.Id, "user-1");

        Assert.Multiple(() =>
        {
            Assert.That(result.Succeeded, Is.True);
            Assert.That(loan.Status, Is.EqualTo(LoanStatus.Returned));
            Assert.That(loan.ReturnDate, Is.Not.Null);
            Assert.That(copy.Status, Is.EqualTo(CopyStatus.Available));
        });
    }

    [Test]
    public async Task ReturnLoanAsync_WithWaitingQueue_PromotesEarliestWaiterAndHoldsCopyReserved()
    {
        var media = TestDbFactory.CreateMusicMedia();
        var copy = TestDbFactory.CreateCopy(media.Id, "MV-MUS-1", CopyStatus.Loaned);
        var loan = new Loan
        {
            Id = Guid.NewGuid(),
            PhysicalCopyId = copy.Id,
            UserId = "borrower",
            LoanDate = DateTime.UtcNow.AddDays(-7),
            DueDate = DateTime.UtcNow.AddDays(7),
            Status = LoanStatus.Active,
        };

        var secondWaiter = new WaitlistEntry
        {
            Id = Guid.NewGuid(),
            MediaItemId = media.Id,
            UserId = "waiter-2",
            RequestedAt = DateTime.UtcNow.AddMinutes(-5),
            Status = WaitlistStatus.Waiting,
        };
        var firstWaiter = new WaitlistEntry
        {
            Id = Guid.NewGuid(),
            MediaItemId = media.Id,
            UserId = "waiter-1",
            RequestedAt = DateTime.UtcNow.AddHours(-2),
            Status = WaitlistStatus.Waiting,
        };

        await this.dbContext.MediaItems.AddAsync(media);
        await this.dbContext.PhysicalCopies.AddAsync(copy);
        await this.dbContext.Loans.AddAsync(loan);
        await this.dbContext.WaitlistEntries.AddRangeAsync(secondWaiter, firstWaiter);
        await this.dbContext.SaveChangesAsync();

        var result = await this.loanService.ReturnLoanAsync(loan.Id, "borrower");

        Assert.Multiple(() =>
        {
            Assert.That(result.Succeeded, Is.True);
            Assert.That(result.Message, Does.Contain("waitlist"));
            Assert.That(loan.Status, Is.EqualTo(LoanStatus.Returned));
            Assert.That(copy.Status, Is.EqualTo(CopyStatus.Reserved));

            Assert.That(firstWaiter.Status, Is.EqualTo(WaitlistStatus.Notified));
            Assert.That(firstWaiter.NotifiedAt, Is.Not.Null);
            Assert.That(firstWaiter.ExpiresAt, Is.Not.Null);
            Assert.That(
                (firstWaiter.ExpiresAt!.Value - firstWaiter.NotifiedAt!.Value).TotalHours,
                Is.EqualTo(EntityValidationConstants.WaitlistEntry.HoldWindowHours).Within(0.01));

            Assert.That(secondWaiter.Status, Is.EqualTo(WaitlistStatus.Waiting));
        });
    }

    [Test]
    public async Task ReturnLoanAsync_ReturnsFailure_WhenInvalidMissingUnauthorizedOrClosed()
    {
        var media = TestDbFactory.CreatePrintMedia();
        var copy = TestDbFactory.CreateCopy(media.Id, "MV-001", CopyStatus.Available);
        var closedLoan = new Loan
        {
            Id = Guid.NewGuid(),
            PhysicalCopyId = copy.Id,
            UserId = "user-1",
            LoanDate = DateTime.UtcNow.AddDays(-10),
            DueDate = DateTime.UtcNow.AddDays(4),
            ReturnDate = DateTime.UtcNow,
            Status = LoanStatus.Returned,
        };

        await this.dbContext.MediaItems.AddAsync(media);
        await this.dbContext.PhysicalCopies.AddAsync(copy);
        await this.dbContext.Loans.AddAsync(closedLoan);
        await this.dbContext.SaveChangesAsync();

        var invalidResult = await this.loanService.ReturnLoanAsync(Guid.Empty, "user-1");
        var missingResult = await this.loanService.ReturnLoanAsync(Guid.NewGuid(), "user-1");
        var wrongUserResult = await this.loanService.ReturnLoanAsync(closedLoan.Id, "user-2");
        var alreadyClosedResult = await this.loanService.ReturnLoanAsync(closedLoan.Id, "user-1");

        Assert.Multiple(() =>
        {
            Assert.That(invalidResult.Succeeded, Is.False);
            Assert.That(missingResult.Succeeded, Is.False);
            Assert.That(wrongUserResult.Succeeded, Is.False);
            Assert.That(wrongUserResult.Message, Does.Contain("not authorized"));
            Assert.That(alreadyClosedResult.Succeeded, Is.False);
            Assert.That(alreadyClosedResult.Message, Does.Contain("already been closed"));
        });
    }

    [Test]
    public async Task HasActiveLoanForMediaAsync_ReturnsTrueOnlyForActiveLoanOfUser()
    {
        var media = TestDbFactory.CreatePrintMedia();
        var copy = TestDbFactory.CreateCopy(media.Id, "MV-001", CopyStatus.Loaned);

        await this.dbContext.MediaItems.AddAsync(media);
        await this.dbContext.PhysicalCopies.AddAsync(copy);
        await this.dbContext.Loans.AddRangeAsync(
            new Loan
            {
                PhysicalCopyId = copy.Id,
                UserId = "active-user",
                LoanDate = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddDays(14),
                Status = LoanStatus.Overdue,
            },
            new Loan
            {
                PhysicalCopyId = copy.Id,
                UserId = "returned-user",
                LoanDate = DateTime.UtcNow.AddDays(-10),
                DueDate = DateTime.UtcNow.AddDays(4),
                ReturnDate = DateTime.UtcNow,
                Status = LoanStatus.Returned,
            });
        await this.dbContext.SaveChangesAsync();

        bool hasActive = await this.loanService.HasActiveLoanForMediaAsync(media.Id, "active-user");
        bool hasReturnedOnly = await this.loanService.HasActiveLoanForMediaAsync(media.Id, "returned-user");

        Assert.Multiple(() =>
        {
            Assert.That(hasActive, Is.True);
            Assert.That(hasReturnedOnly, Is.False);
        });
    }
}
