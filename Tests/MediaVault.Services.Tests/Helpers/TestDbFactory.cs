using MediaVault.Common.Enums;
using MediaVault.Data;
using MediaVault.Data.Models;
using MediaVault.Data.Repository;
using MediaVault.Data.Repository.Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace MediaVault.Services.Tests.Helpers;

public static class TestDbFactory
{
    public static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    public static IRepository<T> CreateRepository<T>(ApplicationDbContext dbContext) where T : class
        => new EfRepository<T>(dbContext);

    public static Mock<UserManager<ApplicationUser>> CreateUserManagerMock(ApplicationDbContext dbContext)
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        var mock = new Mock<UserManager<ApplicationUser>>(
            store.Object,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!);

        mock.Setup(um => um.Users).Returns(dbContext.Users);
        return mock;
    }

    public static PrintMedia CreatePrintMedia(
        string title = "Dune",
        string creator = "Frank Herbert",
        string genre = "Sci-Fi",
        int releaseYear = 1965,
        bool isDeleted = false,
        DateTime? createdOn = null)
        => new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Creator = creator,
            Genre = genre,
            ReleaseYear = releaseYear,
            Description = "A classic science fiction novel set on Arrakis.",
            CoverImageUrl = "/images/covers/dune.jpg",
            PrintFormat = PrintFormat.HardcoverBook,
            Publisher = "Chilton Books",
            PageCount = 412,
            ISBN = "978-0441172719",
            Edition = "1st",
            IsDeleted = isDeleted,
            CreatedOn = createdOn ?? DateTime.UtcNow,
        };

    public static MusicMedia CreateMusicMedia(
        string title = "Dark Side of the Moon",
        string creator = "Pink Floyd",
        string genre = "Progressive Rock",
        int releaseYear = 1973,
        bool isDeleted = false,
        DateTime? createdOn = null)
        => new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Creator = creator,
            Genre = genre,
            ReleaseYear = releaseYear,
            Description = "Iconic progressive rock studio album.",
            CoverImageUrl = "/images/covers/dsotm.jpg",
            MusicFormat = MusicFormat.VinylLP,
            RecordLabel = "Harvest Records",
            TrackCount = 10,
            DurationMinutes = 43,
            CatalogNumber = "SHVL 804",
            IsDeleted = isDeleted,
            CreatedOn = createdOn ?? DateTime.UtcNow,
        };

    public static VideoMedia CreateVideoMedia(
        string title = "Blade Runner 2049",
        string creator = "Denis Villeneuve",
        string genre = "Sci-Fi",
        int releaseYear = 2017,
        bool isSeries = false,
        int? seasonNumber = null,
        bool isDeleted = false,
        DateTime? createdOn = null)
        => new()
        {
            Id = Guid.NewGuid(),
            Title = title,
            Creator = creator,
            Genre = genre,
            ReleaseYear = releaseYear,
            Description = "Neo-noir science fiction film sequel.",
            CoverImageUrl = "/images/covers/br2049.jpg",
            VideoFormat = VideoFormat.UltraHD4K,
            Studio = "Warner Bros.",
            RuntimeMinutes = 164,
            IsSeries = isSeries,
            SeasonNumber = seasonNumber,
            RegionCode = "Region Free",
            IsDeleted = isDeleted,
            CreatedOn = createdOn ?? DateTime.UtcNow,
        };

    public static PhysicalCopy CreateCopy(
        Guid mediaItemId,
        string inventoryNumber,
        CopyStatus status = CopyStatus.Available,
        ItemCondition condition = ItemCondition.Good,
        bool isDeleted = false)
        => new()
        {
            Id = Guid.NewGuid(),
            MediaItemId = mediaItemId,
            InventoryNumber = inventoryNumber,
            Status = status,
            Condition = condition,
            ShelfLocation = "A-1",
            IsDeleted = isDeleted,
            AcquiredOn = DateTime.UtcNow,
        };

    public static ApplicationUser CreateUser(
        string id,
        string email,
        string firstName = "Test",
        string lastName = "User")
        => new()
        {
            Id = id,
            UserName = email,
            Email = email,
            NormalizedUserName = email.ToUpperInvariant(),
            NormalizedEmail = email.ToUpperInvariant(),
            FirstName = firstName,
            LastName = lastName,
            EmailConfirmed = true,
        };
}
