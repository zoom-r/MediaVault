using MediaVault.Common;
using MediaVault.Common.Enums;
using MediaVault.Data;
using MediaVault.Data.Models;
using MediaVault.Services.Data;
using MediaVault.Services.Tests.Helpers;
using MediaVault.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;

namespace MediaVault.Services.Tests;

[TestFixture]
public class AdminMediaServiceTests
{
    private ApplicationDbContext dbContext = null!;
    private Mock<UserManager<ApplicationUser>> userManagerMock = null!;
    private AdminMediaService adminMediaService = null!;

    [SetUp]
    public void SetUp()
    {
        this.dbContext = TestDbFactory.CreateContext();
        this.userManagerMock = TestDbFactory.CreateUserManagerMock(this.dbContext);
        this.adminMediaService = new AdminMediaService(
            TestDbFactory.CreateRepository<MediaItem>(this.dbContext),
            TestDbFactory.CreateRepository<PhysicalCopy>(this.dbContext),
            TestDbFactory.CreateRepository<Loan>(this.dbContext),
            TestDbFactory.CreateRepository<WaitlistEntry>(this.dbContext),
            this.userManagerMock.Object);
    }

    [TearDown]
    public void TearDown()
    {
        this.dbContext.Dispose();
    }

    [Test]
    public async Task GetDashboardStatsAsync_ReturnsAccurateMetricsAcrossEntities()
    {
        var activePrint = TestDbFactory.CreatePrintMedia();
        var archivedMusic = TestDbFactory.CreateMusicMedia(isDeleted: true);

        var availableCopy = TestDbFactory.CreateCopy(activePrint.Id, "MV-01", CopyStatus.Available);
        var loanedCopy = TestDbFactory.CreateCopy(activePrint.Id, "MV-02", CopyStatus.Loaned);
        var deletedCopy = TestDbFactory.CreateCopy(activePrint.Id, "MV-03", CopyStatus.Available, isDeleted: true);

        await this.dbContext.Users.AddRangeAsync(
            TestDbFactory.CreateUser("u1", "a@test.local"),
            TestDbFactory.CreateUser("u2", "b@test.local"));
        await this.dbContext.MediaItems.AddRangeAsync(activePrint, archivedMusic);
        await this.dbContext.PhysicalCopies.AddRangeAsync(availableCopy, loanedCopy, deletedCopy);
        await this.dbContext.Loans.AddRangeAsync(
            new Loan { PhysicalCopyId = loanedCopy.Id, UserId = "u1", Status = LoanStatus.Active, LoanDate = DateTime.UtcNow, DueDate = DateTime.UtcNow.AddDays(14) },
            new Loan { PhysicalCopyId = availableCopy.Id, UserId = "u2", Status = LoanStatus.Returned, LoanDate = DateTime.UtcNow.AddDays(-5), DueDate = DateTime.UtcNow.AddDays(9), ReturnDate = DateTime.UtcNow });
        await this.dbContext.WaitlistEntries.AddRangeAsync(
            new WaitlistEntry { MediaItemId = activePrint.Id, UserId = "u2", Status = WaitlistStatus.Waiting, RequestedAt = DateTime.UtcNow },
            new WaitlistEntry { MediaItemId = activePrint.Id, UserId = "u1", Status = WaitlistStatus.Expired, RequestedAt = DateTime.UtcNow });
        await this.dbContext.SaveChangesAsync();

        var stats = await this.adminMediaService.GetDashboardStatsAsync();

        Assert.Multiple(() =>
        {
            Assert.That(stats.TotalMediaItems, Is.EqualTo(2));
            Assert.That(stats.ActiveMediaItems, Is.EqualTo(1));
            Assert.That(stats.TotalPhysicalCopies, Is.EqualTo(2));
            Assert.That(stats.AvailableCopies, Is.EqualTo(1));
            Assert.That(stats.ActiveLoansCount, Is.EqualTo(1));
            Assert.That(stats.ActiveWaitlistCount, Is.EqualTo(1));
            Assert.That(stats.TotalUsersCount, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task GetAllMediaForAdminAsync_FiltersByIncludeDeletedSearchAndCategory()
    {
        var activePrint = TestDbFactory.CreatePrintMedia(title: "Dune", creator: "Frank Herbert", genre: "Sci-Fi");
        var activeMusic = TestDbFactory.CreateMusicMedia(title: "Random Access Memories", creator: "Daft Punk", genre: "Electronic");
        var archivedVideo = TestDbFactory.CreateVideoMedia(title: "Old Film", creator: "Director", genre: "Sci-Fi", isDeleted: true);

        await this.dbContext.MediaItems.AddRangeAsync(activePrint, activeMusic, archivedVideo);
        await this.dbContext.PhysicalCopies.AddRangeAsync(
            TestDbFactory.CreateCopy(activePrint.Id, "P-1", CopyStatus.Available),
            TestDbFactory.CreateCopy(activePrint.Id, "P-2", CopyStatus.Loaned),
            TestDbFactory.CreateCopy(activePrint.Id, "P-3", CopyStatus.Available, isDeleted: true));
        await this.dbContext.SaveChangesAsync();

        var activeOnly = (await this.adminMediaService.GetAllMediaForAdminAsync()).ToList();
        var filteredPrint = (await this.adminMediaService.GetAllMediaForAdminAsync("herbert", "Print", includeDeleted: false)).ToList();
        var withArchivedVideo = (await this.adminMediaService.GetAllMediaForAdminAsync(null, "Video", includeDeleted: true)).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(activeOnly, Has.Count.EqualTo(2));
            Assert.That(filteredPrint, Has.Count.EqualTo(1));
            Assert.That(filteredPrint[0].TotalCopies, Is.EqualTo(2));
            Assert.That(filteredPrint[0].AvailableCopies, Is.EqualTo(1));
            Assert.That(withArchivedVideo, Has.Count.EqualTo(1));
            Assert.That(withArchivedVideo[0].IsDeleted, Is.True);
        });
    }

    [Test]
    public async Task CreateMediaAsync_CreatesPrintMusicAndVideoSubtypes()
    {
        var printResult = await this.adminMediaService.CreateMediaAsync(new MediaFormInputModel
        {
            MediaType = EntityValidationConstants.MediaItem.PrintDiscriminatorValue,
            Title = "  Watchmen ",
            Creator = "Alan Moore",
            Genre = "Graphic Novel",
            ReleaseYear = 1987,
            Description = "Classic graphic novel.",
            CoverImageUrl = " ",
            PrintFormat = PrintFormat.GraphicNovel,
            Publisher = "DC Comics",
            PageCount = 416,
            ISBN = " 978-1779501127 ",
            Edition = "Deluxe",
        });

        var musicResult = await this.adminMediaService.CreateMediaAsync(new MediaFormInputModel
        {
            MediaType = EntityValidationConstants.MediaItem.MusicDiscriminatorValue,
            Title = "Kid A",
            Creator = "Radiohead",
            Genre = "Alternative",
            ReleaseYear = 2000,
            Description = "Fourth studio album.",
            MusicFormat = MusicFormat.AudioCD,
            RecordLabel = "Parlophone",
            TrackCount = 10,
            DurationMinutes = 50,
            CatalogNumber = "CDKIDA2",
        });

        var videoResult = await this.adminMediaService.CreateMediaAsync(new MediaFormInputModel
        {
            MediaType = EntityValidationConstants.MediaItem.VideoDiscriminatorValue,
            Title = "Chernobyl",
            Creator = "Craig Mazin",
            Genre = "Drama",
            ReleaseYear = 2019,
            Description = "Miniseries dramatization.",
            VideoFormat = VideoFormat.BluRay,
            Studio = "HBO",
            RuntimeMinutes = 330,
            IsSeries = true,
            SeasonNumber = 1,
            RegionCode = "Region A",
        });

        var created = await this.dbContext.MediaItems.ToListAsync();

        Assert.Multiple(() =>
        {
            Assert.That(printResult.Succeeded, Is.True);
            Assert.That(musicResult.Succeeded, Is.True);
            Assert.That(videoResult.Succeeded, Is.True);
            Assert.That(created.OfType<PrintMedia>().Single().Title, Is.EqualTo("Watchmen"));
            Assert.That(created.OfType<PrintMedia>().Single().CoverImageUrl, Is.Null);
            Assert.That(created.OfType<MusicMedia>().Single().RecordLabel, Is.EqualTo("Parlophone"));
            Assert.That(created.OfType<VideoMedia>().Single().SeasonNumber, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task CreateMediaAsync_ReturnsFailure_ForNullUnsupportedOrIncompleteSubtype()
    {
        var nullResult = await this.adminMediaService.CreateMediaAsync(null!);
        var unsupportedResult = await this.adminMediaService.CreateMediaAsync(new MediaFormInputModel
        {
            MediaType = "Podcast",
            Title = "Test",
            Creator = "Author",
            Genre = "Audio",
            ReleaseYear = 2024,
            Description = "Valid length description.",
        });
        var incompletePrint = await this.adminMediaService.CreateMediaAsync(new MediaFormInputModel
        {
            MediaType = EntityValidationConstants.MediaItem.PrintDiscriminatorValue,
            Title = "Incomplete Print",
            Creator = "Author",
            Genre = "Fiction",
            ReleaseYear = 2020,
            Description = "Valid length description.",
        });
        var incompleteSeries = await this.adminMediaService.CreateMediaAsync(new MediaFormInputModel
        {
            MediaType = EntityValidationConstants.MediaItem.VideoDiscriminatorValue,
            Title = "Series Missing Season",
            Creator = "Creator",
            Genre = "Drama",
            ReleaseYear = 2020,
            Description = "Valid length description.",
            VideoFormat = VideoFormat.DVD,
            Studio = "Studio",
            RuntimeMinutes = 120,
            IsSeries = true,
            SeasonNumber = null,
        });

        Assert.Multiple(() =>
        {
            Assert.That(nullResult.Succeeded, Is.False);
            Assert.That(unsupportedResult.Succeeded, Is.False);
            Assert.That(incompletePrint.Succeeded, Is.False);
            Assert.That(incompleteSeries.Succeeded, Is.False);
        });
    }

    [Test]
    public async Task GetMediaForEditAsync_MapsAllSubtypesAndReturnsNullWhenMissingOrInvalid()
    {
        var print = TestDbFactory.CreatePrintMedia();
        var music = TestDbFactory.CreateMusicMedia();
        var video = TestDbFactory.CreateVideoMedia(isSeries: true, seasonNumber: 2);

        await this.dbContext.MediaItems.AddRangeAsync(print, music, video);
        await this.dbContext.SaveChangesAsync();

        var emptyResult = await this.adminMediaService.GetMediaForEditAsync(Guid.Empty);
        var missingResult = await this.adminMediaService.GetMediaForEditAsync(Guid.NewGuid());
        var printModel = await this.adminMediaService.GetMediaForEditAsync(print.Id);
        var musicModel = await this.adminMediaService.GetMediaForEditAsync(music.Id);
        var videoModel = await this.adminMediaService.GetMediaForEditAsync(video.Id);

        Assert.Multiple(() =>
        {
            Assert.That(emptyResult, Is.Null);
            Assert.That(missingResult, Is.Null);
            Assert.That(printModel!.Publisher, Is.EqualTo(print.Publisher));
            Assert.That(musicModel!.RecordLabel, Is.EqualTo(music.RecordLabel));
            Assert.That(videoModel!.SeasonNumber, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task EditMediaAsync_UpdatesPersistedSubtypeIgnoringTamperedMediaTypeAndHandlesGuards()
    {
        var print = TestDbFactory.CreatePrintMedia();
        var music = TestDbFactory.CreateMusicMedia();
        var video = TestDbFactory.CreateVideoMedia(isSeries: true, seasonNumber: 1);

        await this.dbContext.MediaItems.AddRangeAsync(print, music, video);
        await this.dbContext.SaveChangesAsync();

        // Attempt to post MediaType = "Music" against a PrintMedia row: persisted PrintMedia subtype must still be enforced.
        var tamperedEdit = await this.adminMediaService.EditMediaAsync(print.Id, new MediaFormInputModel
        {
            MediaType = EntityValidationConstants.MediaItem.MusicDiscriminatorValue,
            Title = "Dune Revised",
            Creator = "Frank Herbert",
            Genre = "Sci-Fi",
            ReleaseYear = 1966,
            Description = "Updated description text.",
            CoverImageUrl = "/images/covers/dune-new.jpg",
            PrintFormat = PrintFormat.PaperbackBook,
            Publisher = "Ace Books",
            PageCount = 450,
        });

        var musicEdit = await this.adminMediaService.EditMediaAsync(music.Id, new MediaFormInputModel
        {
            MediaType = EntityValidationConstants.MediaItem.MusicDiscriminatorValue,
            Title = "DSOTM Remaster",
            Creator = "Pink Floyd",
            Genre = "Rock",
            ReleaseYear = 1973,
            Description = "Updated album description.",
            MusicFormat = MusicFormat.VinylLP,
            RecordLabel = "EMI",
            TrackCount = 10,
            DurationMinutes = 43,
        });

        var videoEdit = await this.adminMediaService.EditMediaAsync(video.Id, new MediaFormInputModel
        {
            MediaType = EntityValidationConstants.MediaItem.VideoDiscriminatorValue,
            Title = "Blade Runner Standalone",
            Creator = "Denis Villeneuve",
            Genre = "Sci-Fi",
            ReleaseYear = 2017,
            Description = "Updated film description.",
            VideoFormat = VideoFormat.BluRay,
            Studio = "Sony",
            RuntimeMinutes = 164,
            IsSeries = false,
            SeasonNumber = 99,
        });

        var invalidIdEdit = await this.adminMediaService.EditMediaAsync(Guid.Empty, new MediaFormInputModel());
        var missingEdit = await this.adminMediaService.EditMediaAsync(Guid.NewGuid(), new MediaFormInputModel());
        var invalidMusicFields = await this.adminMediaService.EditMediaAsync(music.Id, new MediaFormInputModel
        {
            MediaType = EntityValidationConstants.MediaItem.MusicDiscriminatorValue,
            Title = "Invalid",
            Creator = "Creator",
            Genre = "Rock",
            ReleaseYear = 2000,
            Description = "Valid length description.",
        });

        Assert.Multiple(() =>
        {
            Assert.That(tamperedEdit.Succeeded, Is.True);
            Assert.That(print.Title, Is.EqualTo("Dune Revised"));
            Assert.That(print.PrintFormat, Is.EqualTo(PrintFormat.PaperbackBook));
            Assert.That(print.Publisher, Is.EqualTo("Ace Books"));

            Assert.That(musicEdit.Succeeded, Is.True);
            Assert.That(music.RecordLabel, Is.EqualTo("EMI"));

            Assert.That(videoEdit.Succeeded, Is.True);
            Assert.That(video.IsSeries, Is.False);
            Assert.That(video.SeasonNumber, Is.Null);

            Assert.That(invalidIdEdit.Succeeded, Is.False);
            Assert.That(missingEdit.Succeeded, Is.False);
            Assert.That(invalidMusicFields.Succeeded, Is.False);
        });
    }

    [Test]
    public async Task SoftDeleteAndRestoreMediaAsync_EnforceCirculationAndStateGuards()
    {
        var archivable = TestDbFactory.CreatePrintMedia(title: "Archivable");
        var inCirculation = TestDbFactory.CreateMusicMedia(title: "In Circulation");
        var reservedCopy = TestDbFactory.CreateCopy(inCirculation.Id, "MV-RES", CopyStatus.Reserved);

        await this.dbContext.MediaItems.AddRangeAsync(archivable, inCirculation);
        await this.dbContext.PhysicalCopies.AddAsync(reservedCopy);
        await this.dbContext.SaveChangesAsync();

        var emptyDelete = await this.adminMediaService.SoftDeleteMediaAsync(Guid.Empty);
        var missingDelete = await this.adminMediaService.SoftDeleteMediaAsync(Guid.NewGuid());
        var blockedDelete = await this.adminMediaService.SoftDeleteMediaAsync(inCirculation.Id);
        var activeRestore = await this.adminMediaService.RestoreMediaAsync(archivable.Id);
        var validDelete = await this.adminMediaService.SoftDeleteMediaAsync(archivable.Id);
        var doubleDelete = await this.adminMediaService.SoftDeleteMediaAsync(archivable.Id);
        var validRestore = await this.adminMediaService.RestoreMediaAsync(archivable.Id);
        var emptyRestore = await this.adminMediaService.RestoreMediaAsync(Guid.Empty);
        var missingRestore = await this.adminMediaService.RestoreMediaAsync(Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(emptyDelete.Succeeded, Is.False);
            Assert.That(missingDelete.Succeeded, Is.False);
            Assert.That(blockedDelete.Succeeded, Is.False);
            Assert.That(blockedDelete.Message, Does.Contain("loaned or held on waitlist"));
            Assert.That(activeRestore.Succeeded, Is.False);
            Assert.That(validDelete.Succeeded, Is.True);
            Assert.That(doubleDelete.Succeeded, Is.False);
            Assert.That(validRestore.Succeeded, Is.True);
            Assert.That(archivable.IsDeleted, Is.False);
            Assert.That(emptyRestore.Succeeded, Is.False);
            Assert.That(missingRestore.Succeeded, Is.False);
        });
    }
}
