using MediaVault.Common;
using MediaVault.Common.Enums;
using MediaVault.Data;
using MediaVault.Data.Models;
using MediaVault.Services.Data;
using MediaVault.Services.Tests.Helpers;
using MediaVault.Web.ViewModels.Media;
using NUnit.Framework;

namespace MediaVault.Services.Tests;

[TestFixture]
public class MediaServiceTests
{
    private ApplicationDbContext dbContext = null!;
    private MediaService mediaService = null!;

    [SetUp]
    public void SetUp()
    {
        this.dbContext = TestDbFactory.CreateContext();
        this.mediaService = new MediaService(
            TestDbFactory.CreateRepository<MediaItem>(this.dbContext),
            TestDbFactory.CreateRepository<PhysicalCopy>(this.dbContext));
    }

    [TearDown]
    public void TearDown()
    {
        this.dbContext.Dispose();
    }

    [Test]
    public async Task GetCatalogAsync_ExcludesSoftDeletedItemsAndCopies()
    {
        var active = TestDbFactory.CreatePrintMedia(title: "Active Book");
        var deleted = TestDbFactory.CreatePrintMedia(title: "Archived Book", isDeleted: true);

        var activeCopy = TestDbFactory.CreateCopy(active.Id, "MV-001", CopyStatus.Available);
        var deletedCopy = TestDbFactory.CreateCopy(active.Id, "MV-002", CopyStatus.Available, isDeleted: true);

        await this.dbContext.MediaItems.AddRangeAsync(active, deleted);
        await this.dbContext.PhysicalCopies.AddRangeAsync(activeCopy, deletedCopy);
        await this.dbContext.SaveChangesAsync();

        var result = await this.mediaService.GetCatalogAsync(new MediaCatalogQueryViewModel());
        var items = result.Items.ToList();

        Assert.Multiple(() =>
        {
            Assert.That(result.TotalItems, Is.EqualTo(1));
            Assert.That(items, Has.Count.EqualTo(1));
            Assert.That(items[0].Title, Is.EqualTo("Active Book"));
            Assert.That(items[0].TotalCopies, Is.EqualTo(1));
            Assert.That(items[0].AvailableCopies, Is.EqualTo(1));
        });
    }

    [TestCase("Print", "Dune")]
    [TestCase("Music", "Dark Side of the Moon")]
    [TestCase("Video", "Blade Runner 2049")]
    public async Task GetCatalogAsync_FiltersByCategory(string category, string expectedTitle)
    {
        await this.dbContext.MediaItems.AddRangeAsync(
            TestDbFactory.CreatePrintMedia(),
            TestDbFactory.CreateMusicMedia(),
            TestDbFactory.CreateVideoMedia());
        await this.dbContext.SaveChangesAsync();

        var result = await this.mediaService.GetCatalogAsync(new MediaCatalogQueryViewModel
        {
            Category = category,
        });

        var items = result.Items.ToList();
        Assert.Multiple(() =>
        {
            Assert.That(items, Has.Count.EqualTo(1));
            Assert.That(items[0].Title, Is.EqualTo(expectedTitle));
        });
    }

    [Test]
    public async Task GetCatalogAsync_FiltersBySearchTermGenreAndOnlyAvailable()
    {
        var match = TestDbFactory.CreatePrintMedia(title: "Neuromancer", creator: "William Gibson", genre: "Cyberpunk");
        var noCopies = TestDbFactory.CreatePrintMedia(title: "Snow Crash", creator: "Neal Stephenson", genre: "Cyberpunk");
        var otherGenre = TestDbFactory.CreateMusicMedia(title: "Homework", creator: "Daft Punk", genre: "Electronic");

        await this.dbContext.MediaItems.AddRangeAsync(match, noCopies, otherGenre);
        await this.dbContext.PhysicalCopies.AddRangeAsync(
            TestDbFactory.CreateCopy(match.Id, "MV-CYB-1", CopyStatus.Available),
            TestDbFactory.CreateCopy(noCopies.Id, "MV-CYB-2", CopyStatus.Loaned),
            TestDbFactory.CreateCopy(otherGenre.Id, "MV-ELC-1", CopyStatus.Available));
        await this.dbContext.SaveChangesAsync();

        var result = await this.mediaService.GetCatalogAsync(new MediaCatalogQueryViewModel
        {
            SearchTerm = "  gibson ",
            Genre = "cyberpunk",
            OnlyAvailable = true,
        });

        var items = result.Items.ToList();
        Assert.Multiple(() =>
        {
            Assert.That(items, Has.Count.EqualTo(1));
            Assert.That(items[0].Id, Is.EqualTo(match.Id));
            Assert.That(result.AvailableGenres, Is.EquivalentTo(["Cyberpunk", "Electronic"]));
        });
    }

    [Test]
    public async Task GetCatalogAsync_SortsAndPaginatesWithPageClamping()
    {
        var now = DateTime.UtcNow;
        var items = Enumerable.Range(1, 10)
            .Select(i => TestDbFactory.CreatePrintMedia(
                title: $"Book {i:D2}",
                releaseYear: 2000 + i,
                createdOn: now.AddMinutes(-i)))
            .ToList();

        await this.dbContext.MediaItems.AddRangeAsync(items);
        await this.dbContext.SaveChangesAsync();

        var sortedByTitle = await this.mediaService.GetCatalogAsync(new MediaCatalogQueryViewModel
        {
            SortBy = "title",
            CurrentPage = 0,
            PageSize = 0,
        });

        var sortedByYearDesc = await this.mediaService.GetCatalogAsync(new MediaCatalogQueryViewModel
        {
            SortBy = "year_desc",
            CurrentPage = 99,
        });

        var sortedByYearAsc = await this.mediaService.GetCatalogAsync(new MediaCatalogQueryViewModel
        {
            SortBy = "year_asc",
            CurrentPage = 1,
        });

        Assert.Multiple(() =>
        {
            Assert.That(sortedByTitle.PageSize, Is.EqualTo(GeneralApplicationConstants.DefaultPageSize));
            Assert.That(sortedByTitle.CurrentPage, Is.EqualTo(1));
            Assert.That(sortedByTitle.TotalPages, Is.EqualTo(2));
            Assert.That(sortedByTitle.Items.First().Title, Is.EqualTo("Book 01"));

            Assert.That(sortedByYearDesc.CurrentPage, Is.EqualTo(2));
            Assert.That(sortedByYearDesc.Items.Count(), Is.EqualTo(2));
            Assert.That(sortedByYearDesc.Items.Last().ReleaseYear, Is.EqualTo(2001));

            Assert.That(sortedByYearAsc.Items.First().ReleaseYear, Is.EqualTo(2001));
        });
    }

    [Test]
    public async Task GetDetailsByIdAsync_ReturnsNull_WhenMissingOrSoftDeleted()
    {
        var deleted = TestDbFactory.CreatePrintMedia(isDeleted: true);
        await this.dbContext.MediaItems.AddAsync(deleted);
        await this.dbContext.SaveChangesAsync();

        var missingResult = await this.mediaService.GetDetailsByIdAsync(Guid.NewGuid());
        var deletedResult = await this.mediaService.GetDetailsByIdAsync(deleted.Id);

        Assert.Multiple(() =>
        {
            Assert.That(missingResult, Is.Null);
            Assert.That(deletedResult, Is.Null);
        });
    }

    [Test]
    public async Task GetDetailsByIdAsync_MapsPrintMusicAndVideoSubtypesAndCounts()
    {
        var print = TestDbFactory.CreatePrintMedia();
        var music = TestDbFactory.CreateMusicMedia();
        var video = TestDbFactory.CreateVideoMedia(isSeries: true, seasonNumber: 1);

        var copyB = TestDbFactory.CreateCopy(print.Id, "MV-B", CopyStatus.Loaned);
        var copyA = TestDbFactory.CreateCopy(print.Id, "MV-A", CopyStatus.Available);
        var deletedCopy = TestDbFactory.CreateCopy(print.Id, "MV-Z", CopyStatus.Available, isDeleted: true);

        var waiter = new WaitlistEntry
        {
            MediaItemId = print.Id,
            UserId = "user-1",
            RequestedAt = DateTime.UtcNow,
            Status = WaitlistStatus.Waiting,
        };
        var fulfilledWaiter = new WaitlistEntry
        {
            MediaItemId = print.Id,
            UserId = "user-2",
            RequestedAt = DateTime.UtcNow.AddHours(-1),
            Status = WaitlistStatus.Fulfilled,
        };

        await this.dbContext.MediaItems.AddRangeAsync(print, music, video);
        await this.dbContext.PhysicalCopies.AddRangeAsync(copyB, copyA, deletedCopy);
        await this.dbContext.WaitlistEntries.AddRangeAsync(waiter, fulfilledWaiter);
        await this.dbContext.SaveChangesAsync();

        var printDetails = await this.mediaService.GetDetailsByIdAsync(print.Id);
        var musicDetails = await this.mediaService.GetDetailsByIdAsync(music.Id);
        var videoDetails = await this.mediaService.GetDetailsByIdAsync(video.Id);

        Assert.Multiple(() =>
        {
            Assert.That(printDetails, Is.Not.Null);
            Assert.That(printDetails!.MediaType, Is.EqualTo("Print"));
            Assert.That(printDetails.FormatLabel, Is.EqualTo("Hardcover Book"));
            Assert.That(printDetails.Publisher, Is.EqualTo(print.Publisher));
            Assert.That(printDetails.PageCount, Is.EqualTo(print.PageCount));
            Assert.That(printDetails.TotalCopies, Is.EqualTo(2));
            Assert.That(printDetails.AvailableCopies, Is.EqualTo(1));
            Assert.That(printDetails.WaitlistCount, Is.EqualTo(1));
            Assert.That(printDetails.Copies.Select(c => c.InventoryNumber), Is.EqualTo(new[] { "MV-A", "MV-B" }));

            Assert.That(musicDetails, Is.Not.Null);
            Assert.That(musicDetails!.FormatLabel, Is.EqualTo("Vinyl LP"));
            Assert.That(musicDetails.RecordLabel, Is.EqualTo(music.RecordLabel));
            Assert.That(musicDetails.TrackCount, Is.EqualTo(music.TrackCount));

            Assert.That(videoDetails, Is.Not.Null);
            Assert.That(videoDetails!.FormatLabel, Is.EqualTo("4K UHD"));
            Assert.That(videoDetails.Studio, Is.EqualTo(video.Studio));
            Assert.That(videoDetails.IsSeries, Is.True);
            Assert.That(videoDetails.SeasonNumber, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task GetHomeSummaryAsync_ReturnsAccurateCountsAndUpToFourFeaturedItems()
    {
        var now = DateTime.UtcNow;
        var p1 = TestDbFactory.CreatePrintMedia(title: "P1", createdOn: now.AddMinutes(-1));
        var p2 = TestDbFactory.CreatePrintMedia(title: "P2", createdOn: now.AddMinutes(-2));
        var m1 = TestDbFactory.CreateMusicMedia(title: "M1", createdOn: now.AddMinutes(-3));
        var v1 = TestDbFactory.CreateVideoMedia(title: "V1", createdOn: now.AddMinutes(-4));
        var p3 = TestDbFactory.CreatePrintMedia(title: "P3", createdOn: now.AddMinutes(-5));
        var deleted = TestDbFactory.CreateVideoMedia(title: "Deleted", isDeleted: true, createdOn: now);

        await this.dbContext.MediaItems.AddRangeAsync(p1, p2, m1, v1, p3, deleted);
        await this.dbContext.PhysicalCopies.AddRangeAsync(
            TestDbFactory.CreateCopy(p1.Id, "C1", CopyStatus.Available),
            TestDbFactory.CreateCopy(m1.Id, "C2", CopyStatus.Loaned),
            TestDbFactory.CreateCopy(deleted.Id, "C3", CopyStatus.Available));
        await this.dbContext.SaveChangesAsync();

        var summary = await this.mediaService.GetHomeSummaryAsync();

        Assert.Multiple(() =>
        {
            Assert.That(summary.TotalTitles, Is.EqualTo(5));
            Assert.That(summary.PrintCount, Is.EqualTo(3));
            Assert.That(summary.MusicCount, Is.EqualTo(1));
            Assert.That(summary.VideoCount, Is.EqualTo(1));
            Assert.That(summary.AvailableCopiesCount, Is.EqualTo(1));
            Assert.That(summary.FeaturedItems.Count(), Is.EqualTo(4));
            Assert.That(summary.FeaturedItems.First().Title, Is.EqualTo("P1"));
        });
    }

    [Test]
    public async Task GetDistinctGenresAsync_ReturnsSortedUniqueActiveGenres()
    {
        await this.dbContext.MediaItems.AddRangeAsync(
            TestDbFactory.CreatePrintMedia(genre: "Sci-Fi"),
            TestDbFactory.CreateVideoMedia(genre: "Sci-Fi"),
            TestDbFactory.CreateMusicMedia(genre: "Ambient"),
            TestDbFactory.CreatePrintMedia(genre: "Hidden", isDeleted: true));
        await this.dbContext.SaveChangesAsync();

        var genres = (await this.mediaService.GetDistinctGenresAsync()).ToList();

        Assert.That(genres, Is.EqualTo(new[] { "Ambient", "Sci-Fi" }));
    }
}
