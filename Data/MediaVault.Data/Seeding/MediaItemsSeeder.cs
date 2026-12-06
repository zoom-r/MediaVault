using MediaVault.Common.Enums;
using MediaVault.Data.Models;
using MediaVault.Data.Seeding.Contracts;
using Microsoft.EntityFrameworkCore;

namespace MediaVault.Data.Seeding;

internal class MediaItemsSeeder : ISeeder
{
    public async Task SeedAsync(ApplicationDbContext dbContext, IServiceProvider serviceProvider)
    {
        if (await dbContext.MediaItems.AnyAsync())
        {
            return;
        }

        var mediaItems = new List<MediaItem>
        {
            // PrintMedia (4)
            new PrintMedia
            {
                Id = SeedConstants.DunePrintId,
                Title = "Dune",
                Creator = "Frank Herbert",
                Genre = "Sci-Fi",
                ReleaseYear = 1965,
                Description = "Epic science fiction novel set on the desert planet Arrakis, following Paul Atreides amidst political intrigue and ecological destiny.",
                CoverImageUrl = "/images/covers/dune.jpg",
                CreatedOn = new DateTime(2026, 1, 10, 10, 0, 0, DateTimeKind.Utc),
                PrintFormat = PrintFormat.HardcoverBook,
                ISBN = "978-0441172719",
                Publisher = "Chilton Books",
                PageCount = 412,
                Edition = "Deluxe Hardcover Edition",
            },
            new PrintMedia
            {
                Id = SeedConstants.BerserkPrintId,
                Title = "Berserk Deluxe Volume 1",
                Creator = "Kentaro Miura",
                Genre = "Dark Fantasy",
                ReleaseYear = 2019,
                Description = "Oversized hardcover collection of Kentaro Miura's dark fantasy manga chronicling the Black Swordsman Guts.",
                CoverImageUrl = "/images/covers/berserk-vol1.jpg",
                CreatedOn = new DateTime(2026, 1, 12, 10, 0, 0, DateTimeKind.Utc),
                PrintFormat = PrintFormat.Manga,
                ISBN = "978-1506711980",
                Publisher = "Dark Horse Comics",
                PageCount = 696,
                Edition = "Deluxe Edition",
            },
            new PrintMedia
            {
                Id = SeedConstants.WatchmenPrintId,
                Title = "Watchmen",
                Creator = "Alan Moore & Dave Gibbons",
                Genre = "Sci-Fi",
                ReleaseYear = 1987,
                Description = "Deconstructive graphic novel set in an alternate Cold War America where retired vigilantes investigate a conspiracy.",
                CoverImageUrl = "/images/covers/watchmen.jpg",
                CreatedOn = new DateTime(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc),
                PrintFormat = PrintFormat.GraphicNovel,
                ISBN = "978-1779501127",
                Publisher = "DC Comics",
                PageCount = 416,
                Edition = "2019 Edition",
            },
            new PrintMedia
            {
                Id = SeedConstants.GhibliArtbookPrintId,
                Title = "The Art of Spirited Away",
                Creator = "Hayao Miyazaki",
                Genre = "Art & Animation",
                ReleaseYear = 2002,
                Description = "Full-color collection of watercolor concept art, character sketches, and background paintings from Studio Ghibli's Spirited Away.",
                CoverImageUrl = "/images/covers/art-of-spirited-away.jpg",
                CreatedOn = new DateTime(2026, 1, 18, 10, 0, 0, DateTimeKind.Utc),
                PrintFormat = PrintFormat.Artbook,
                ISBN = "978-1569317778",
                Publisher = "VIZ Media",
                PageCount = 240,
                Edition = "Hardcover Artbook",
            },

            // MusicMedia (3)
            new MusicMedia
            {
                Id = SeedConstants.DarkSideMusicId,
                Title = "The Dark Side of the Moon",
                Creator = "Pink Floyd",
                Genre = "Progressive Rock",
                ReleaseYear = 1973,
                Description = "Iconic concept album exploring time, mortality, greed, and mental health through pioneering studio production.",
                CoverImageUrl = "/images/covers/dark-side.jpg",
                CreatedOn = new DateTime(2026, 1, 20, 10, 0, 0, DateTimeKind.Utc),
                MusicFormat = MusicFormat.VinylLP,
                RecordLabel = "Harvest Records",
                TrackCount = 10,
                DurationMinutes = 43,
                CatalogNumber = "SHVL 804",
            },
            new MusicMedia
            {
                Id = SeedConstants.RandomAccessMemoriesMusicId,
                Title = "Random Access Memories",
                Creator = "Daft Punk",
                Genre = "Electronic",
                ReleaseYear = 2013,
                Description = "Grammy-winning homage to late-1970s and early-1980s disco, funk, and analog studio musicianship.",
                CoverImageUrl = "/images/covers/random-access-memories.jpg",
                CreatedOn = new DateTime(2026, 1, 22, 10, 0, 0, DateTimeKind.Utc),
                MusicFormat = MusicFormat.AudioCD,
                RecordLabel = "Columbia Records",
                TrackCount = 13,
                DurationMinutes = 74,
                CatalogNumber = "88883716862",
            },
            new MusicMedia
            {
                Id = SeedConstants.OkComputerMusicId,
                Title = "OK Computer",
                Creator = "Radiohead",
                Genre = "Alternative Rock",
                ReleaseYear = 1997,
                Description = "Landmark art-rock album examining modern alienation, consumerism, and technology at the turn of the millennium.",
                CoverImageUrl = "/images/covers/ok-computer.jpg",
                CreatedOn = new DateTime(2026, 1, 25, 10, 0, 0, DateTimeKind.Utc),
                MusicFormat = MusicFormat.Cassette,
                RecordLabel = "Parlophone",
                TrackCount = 12,
                DurationMinutes = 53,
                CatalogNumber = "TCNODATA 02",
            },

            // VideoMedia (3)
            new VideoMedia
            {
                Id = SeedConstants.BladeRunnerVideoId,
                Title = "Blade Runner 2049",
                Creator = "Denis Villeneuve",
                Genre = "Sci-Fi",
                ReleaseYear = 2017,
                Description = "A young blade runner uncovers a long-buried secret that leads him to track down former blade runner Rick Deckard.",
                CoverImageUrl = "/images/covers/blade-runner-2049.jpg",
                CreatedOn = new DateTime(2026, 1, 28, 10, 0, 0, DateTimeKind.Utc),
                VideoFormat = VideoFormat.UltraHD4K,
                Studio = "Warner Bros.",
                RuntimeMinutes = 164,
                IsSeries = false,
                SeasonNumber = null,
                RegionCode = "Region Free",
            },
            new VideoMedia
            {
                Id = SeedConstants.ChernobylVideoId,
                Title = "Chernobyl",
                Creator = "Craig Mazin",
                Genre = "Drama",
                ReleaseYear = 2019,
                Description = "Five-part historical miniseries dramatizing the 1986 Chernobyl nuclear disaster and the extraordinary cleanup effort.",
                CoverImageUrl = "/images/covers/chernobyl.jpg",
                CreatedOn = new DateTime(2026, 2, 1, 10, 0, 0, DateTimeKind.Utc),
                VideoFormat = VideoFormat.BluRay,
                Studio = "HBO",
                RuntimeMinutes = 330,
                IsSeries = true,
                SeasonNumber = 1,
                RegionCode = "Region B",
            },
            new VideoMedia
            {
                Id = SeedConstants.MatrixVideoId,
                Title = "The Matrix",
                Creator = "The Wachowskis",
                Genre = "Sci-Fi",
                ReleaseYear = 1999,
                Description = "A computer hacker learns the true nature of reality and his role in the rebellion against machine overlords.",
                CoverImageUrl = "/images/covers/the-matrix.jpg",
                CreatedOn = new DateTime(2026, 2, 4, 10, 0, 0, DateTimeKind.Utc),
                VideoFormat = VideoFormat.DVD,
                Studio = "Warner Bros.",
                RuntimeMinutes = 136,
                IsSeries = false,
                SeasonNumber = null,
                RegionCode = "Region 2",
            },
        };

        await dbContext.MediaItems.AddRangeAsync(mediaItems);
    }
}
