using MediaVault.Common.Enums;
using MediaVault.Data;
using MediaVault.Data.Models;
using MediaVault.Services.Data;
using MediaVault.Services.Tests.Helpers;
using MediaVault.Web.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace MediaVault.Services.Tests;

[TestFixture]
public class AdminCopyServiceTests
{
    private ApplicationDbContext dbContext = null!;
    private AdminCopyService adminCopyService = null!;

    [SetUp]
    public void SetUp()
    {
        this.dbContext = TestDbFactory.CreateContext();
        this.adminCopyService = new AdminCopyService(
            TestDbFactory.CreateRepository<PhysicalCopy>(this.dbContext),
            TestDbFactory.CreateRepository<MediaItem>(this.dbContext),
            TestDbFactory.CreateRepository<Loan>(this.dbContext));
    }

    [TearDown]
    public void TearDown()
    {
        this.dbContext.Dispose();
    }

    [Test]
    public async Task GetCopiesAsync_FiltersByMediaItemAndIncludeDeletedAndLoadsOptions()
    {
        var dune = TestDbFactory.CreatePrintMedia(title: "Dune");
        var matrix = TestDbFactory.CreateVideoMedia(title: "The Matrix");
        var archived = TestDbFactory.CreateMusicMedia(title: "Archived Album", isDeleted: true);

        await this.dbContext.MediaItems.AddRangeAsync(dune, matrix, archived);
        await this.dbContext.PhysicalCopies.AddRangeAsync(
            TestDbFactory.CreateCopy(dune.Id, "MV-001", CopyStatus.Available),
            TestDbFactory.CreateCopy(dune.Id, "MV-002", CopyStatus.Available, isDeleted: true),
            TestDbFactory.CreateCopy(matrix.Id, "MV-003", CopyStatus.Loaned));
        await this.dbContext.SaveChangesAsync();

        var filtered = await this.adminCopyService.GetCopiesAsync(dune.Id, includeDeleted: false);
        var withDeleted = await this.adminCopyService.GetCopiesAsync(dune.Id, includeDeleted: true);

        Assert.Multiple(() =>
        {
            Assert.That(filtered.MediaOptions.Count(), Is.EqualTo(2));
            Assert.That(filtered.Copies.Count(), Is.EqualTo(1));
            Assert.That(filtered.Copies.Single().InventoryNumber, Is.EqualTo("MV-001"));
            Assert.That(withDeleted.Copies.Count(), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task CreateCopyAsync_CreatesTrimmedCopyAndRejectsDuplicateOrMissingMedia()
    {
        var active = TestDbFactory.CreatePrintMedia();
        var archived = TestDbFactory.CreateMusicMedia(isDeleted: true);
        var existingCopy = TestDbFactory.CreateCopy(active.Id, "MV-PRT-001");

        await this.dbContext.MediaItems.AddRangeAsync(active, archived);
        await this.dbContext.PhysicalCopies.AddAsync(existingCopy);
        await this.dbContext.SaveChangesAsync();

        var invalidPayload = await this.adminCopyService.CreateCopyAsync(new PhysicalCopyInputModel
        {
            MediaItemId = Guid.Empty,
            InventoryNumber = "",
        });
        var archivedMediaResult = await this.adminCopyService.CreateCopyAsync(new PhysicalCopyInputModel
        {
            MediaItemId = archived.Id,
            InventoryNumber = "MV-NEW-1",
        });
        var duplicateResult = await this.adminCopyService.CreateCopyAsync(new PhysicalCopyInputModel
        {
            MediaItemId = active.Id,
            InventoryNumber = "mv-prt-001",
        });
        var validResult = await this.adminCopyService.CreateCopyAsync(new PhysicalCopyInputModel
        {
            MediaItemId = active.Id,
            InventoryNumber = " MV-PRT-002 ",
            Condition = ItemCondition.Mint,
            Status = CopyStatus.Available,
            ShelfLocation = " A-2 ",
            Notes = "  Signed edition ",
        });

        var created = await this.dbContext.PhysicalCopies
            .FirstOrDefaultAsync(c => c.InventoryNumber == "MV-PRT-002");

        Assert.Multiple(() =>
        {
            Assert.That(invalidPayload.Succeeded, Is.False);
            Assert.That(archivedMediaResult.Succeeded, Is.False);
            Assert.That(duplicateResult.Succeeded, Is.False);
            Assert.That(duplicateResult.Message, Does.Contain("already in use"));
            Assert.That(validResult.Succeeded, Is.True);
            Assert.That(created, Is.Not.Null);
            Assert.That(created!.ShelfLocation, Is.EqualTo("A-2"));
            Assert.That(created.Notes, Is.EqualTo("Signed edition"));
        });
    }

    [Test]
    public async Task GetCopyForEditAsync_And_EditCopyAsync_EnforceGuardsAndUpdateFields()
    {
        var media = TestDbFactory.CreatePrintMedia();
        var copy1 = TestDbFactory.CreateCopy(media.Id, "MV-001", CopyStatus.Loaned);
        var copy2 = TestDbFactory.CreateCopy(media.Id, "MV-002", CopyStatus.Available);

        await this.dbContext.MediaItems.AddAsync(media);
        await this.dbContext.PhysicalCopies.AddRangeAsync(copy1, copy2);
        await this.dbContext.Loans.AddAsync(new Loan
        {
            PhysicalCopyId = copy1.Id,
            UserId = "user-1",
            LoanDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(14),
            Status = LoanStatus.Active,
        });
        await this.dbContext.SaveChangesAsync();

        var emptyEditGet = await this.adminCopyService.GetCopyForEditAsync(Guid.Empty);
        var missingEditGet = await this.adminCopyService.GetCopyForEditAsync(Guid.NewGuid());
        var editModel = await this.adminCopyService.GetCopyForEditAsync(copy2.Id);

        var missingPost = await this.adminCopyService.EditCopyAsync(Guid.NewGuid(), new PhysicalCopyInputModel
        {
            MediaItemId = media.Id,
            InventoryNumber = "MV-999",
        });
        var missingMediaPost = await this.adminCopyService.EditCopyAsync(copy2.Id, new PhysicalCopyInputModel
        {
            MediaItemId = Guid.NewGuid(),
            InventoryNumber = "MV-002",
        });
        var duplicateInventoryPost = await this.adminCopyService.EditCopyAsync(copy2.Id, new PhysicalCopyInputModel
        {
            MediaItemId = media.Id,
            InventoryNumber = "mv-001",
        });
        var blockedStatusPost = await this.adminCopyService.EditCopyAsync(copy1.Id, new PhysicalCopyInputModel
        {
            MediaItemId = media.Id,
            InventoryNumber = "MV-001",
            Status = CopyStatus.Available,
        });
        var validPost = await this.adminCopyService.EditCopyAsync(copy2.Id, new PhysicalCopyInputModel
        {
            MediaItemId = media.Id,
            InventoryNumber = "MV-002",
            Condition = ItemCondition.Fair,
            Status = CopyStatus.InMaintenance,
            ShelfLocation = "Repair",
        });

        Assert.Multiple(() =>
        {
            Assert.That(emptyEditGet, Is.Null);
            Assert.That(missingEditGet, Is.Null);
            Assert.That(editModel, Is.Not.Null);
            Assert.That(editModel!.MediaOptions.Count(), Is.EqualTo(1));
            Assert.That(missingPost.Succeeded, Is.False);
            Assert.That(missingMediaPost.Succeeded, Is.False);
            Assert.That(duplicateInventoryPost.Succeeded, Is.False);
            Assert.That(blockedStatusPost.Succeeded, Is.False);
            Assert.That(blockedStatusPost.Message, Does.Contain("active loan"));
            Assert.That(validPost.Succeeded, Is.True);
            Assert.That(copy2.Condition, Is.EqualTo(ItemCondition.Fair));
            Assert.That(copy2.Status, Is.EqualTo(CopyStatus.InMaintenance));
        });
    }

    [Test]
    public async Task SoftDeleteAndRestoreCopyAsync_EnforceCirculationAndStateGuards()
    {
        var media = TestDbFactory.CreatePrintMedia();
        var available = TestDbFactory.CreateCopy(media.Id, "MV-AV", CopyStatus.Available);
        var loaned = TestDbFactory.CreateCopy(media.Id, "MV-LN", CopyStatus.Loaned);

        await this.dbContext.MediaItems.AddAsync(media);
        await this.dbContext.PhysicalCopies.AddRangeAsync(available, loaned);
        await this.dbContext.SaveChangesAsync();

        var emptyDelete = await this.adminCopyService.SoftDeleteCopyAsync(Guid.Empty);
        var missingDelete = await this.adminCopyService.SoftDeleteCopyAsync(Guid.NewGuid());
        var loanedDelete = await this.adminCopyService.SoftDeleteCopyAsync(loaned.Id);
        var activeRestore = await this.adminCopyService.RestoreCopyAsync(available.Id);
        var validDelete = await this.adminCopyService.SoftDeleteCopyAsync(available.Id);
        var doubleDelete = await this.adminCopyService.SoftDeleteCopyAsync(available.Id);
        var validRestore = await this.adminCopyService.RestoreCopyAsync(available.Id);
        var emptyRestore = await this.adminCopyService.RestoreCopyAsync(Guid.Empty);
        var missingRestore = await this.adminCopyService.RestoreCopyAsync(Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(emptyDelete.Succeeded, Is.False);
            Assert.That(missingDelete.Succeeded, Is.False);
            Assert.That(loanedDelete.Succeeded, Is.False);
            Assert.That(activeRestore.Succeeded, Is.False);
            Assert.That(validDelete.Succeeded, Is.True);
            Assert.That(doubleDelete.Succeeded, Is.False);
            Assert.That(validRestore.Succeeded, Is.True);
            Assert.That(available.IsDeleted, Is.False);
            Assert.That(emptyRestore.Succeeded, Is.False);
            Assert.That(missingRestore.Succeeded, Is.False);
        });
    }
}
