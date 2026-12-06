using MediaVault.Common.Enums;
using MediaVault.Data.Models;
using MediaVault.Data.Seeding.Contracts;
using Microsoft.EntityFrameworkCore;

namespace MediaVault.Data.Seeding;

internal class PhysicalCopiesSeeder : ISeeder
{
    public async Task SeedAsync(ApplicationDbContext dbContext, IServiceProvider serviceProvider)
    {
        if (await dbContext.PhysicalCopies.AnyAsync())
        {
            return;
        }

        var copies = new List<PhysicalCopy>
        {
            // Dune (2 copies: 1 Available, 1 Loaned)
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.DunePrintId,
                InventoryNumber = "MV-PRT-0001",
                Condition = ItemCondition.Mint,
                Status = CopyStatus.Available,
                ShelfLocation = "Aisle A / Shelf 1",
                AcquiredOn = new DateTime(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc),
                Notes = "First archival copy",
            },
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.DunePrintId,
                InventoryNumber = "MV-PRT-0002",
                Condition = ItemCondition.Good,
                Status = CopyStatus.Loaned,
                ShelfLocation = "Aisle A / Shelf 1",
                AcquiredOn = new DateTime(2026, 1, 11, 12, 0, 0, DateTimeKind.Utc),
                Notes = "Circulating reading copy",
            },

            // Berserk Deluxe Volume 1 (2 copies: 0 Available -> ready for Waitlist testing)
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.BerserkPrintId,
                InventoryNumber = "MV-PRT-0003",
                Condition = ItemCondition.Good,
                Status = CopyStatus.Loaned,
                ShelfLocation = "Aisle A / Shelf 3",
                AcquiredOn = new DateTime(2026, 1, 12, 12, 0, 0, DateTimeKind.Utc),
                Notes = "Currently checked out",
            },
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.BerserkPrintId,
                InventoryNumber = "MV-PRT-0004",
                Condition = ItemCondition.Fair,
                Status = CopyStatus.InMaintenance,
                ShelfLocation = "Repair Desk",
                AcquiredOn = new DateTime(2026, 1, 13, 12, 0, 0, DateTimeKind.Utc),
                Notes = "Spine re-gluing in progress",
            },

            // Watchmen (2 copies: 1 Available, 1 Reserved)
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.WatchmenPrintId,
                InventoryNumber = "MV-PRT-0005",
                Condition = ItemCondition.Mint,
                Status = CopyStatus.Available,
                ShelfLocation = "Aisle B / Shelf 2",
                AcquiredOn = new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc),
            },
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.WatchmenPrintId,
                InventoryNumber = "MV-PRT-0006",
                Condition = ItemCondition.Good,
                Status = CopyStatus.Reserved,
                ShelfLocation = "Hold Shelf",
                AcquiredOn = new DateTime(2026, 1, 16, 12, 0, 0, DateTimeKind.Utc),
                Notes = "Held for pickup",
            },

            // The Art of Spirited Away (1 copy: Available)
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.GhibliArtbookPrintId,
                InventoryNumber = "MV-PRT-0007",
                Condition = ItemCondition.Mint,
                Status = CopyStatus.Available,
                ShelfLocation = "Aisle B / Shelf 4",
                AcquiredOn = new DateTime(2026, 1, 18, 12, 0, 0, DateTimeKind.Utc),
                Notes = "Includes slipcase",
            },

            // The Dark Side of the Moon (2 copies: 1 Available, 1 Loaned)
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.DarkSideMusicId,
                InventoryNumber = "MV-MUS-0001",
                Condition = ItemCondition.Mint,
                Status = CopyStatus.Available,
                ShelfLocation = "Audio Rack 1 / Bin A",
                AcquiredOn = new DateTime(2026, 1, 20, 12, 0, 0, DateTimeKind.Utc),
                Notes = "180g gatefold pressing",
            },
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.DarkSideMusicId,
                InventoryNumber = "MV-MUS-0002",
                Condition = ItemCondition.Good,
                Status = CopyStatus.Loaned,
                ShelfLocation = "Audio Rack 1 / Bin A",
                AcquiredOn = new DateTime(2026, 1, 21, 12, 0, 0, DateTimeKind.Utc),
            },

            // Random Access Memories (2 copies: 2 Available)
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.RandomAccessMemoriesMusicId,
                InventoryNumber = "MV-MUS-0003",
                Condition = ItemCondition.Mint,
                Status = CopyStatus.Available,
                ShelfLocation = "Audio Rack 2 / Shelf 1",
                AcquiredOn = new DateTime(2026, 1, 22, 12, 0, 0, DateTimeKind.Utc),
            },
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.RandomAccessMemoriesMusicId,
                InventoryNumber = "MV-MUS-0004",
                Condition = ItemCondition.Good,
                Status = CopyStatus.Available,
                ShelfLocation = "Audio Rack 2 / Shelf 1",
                AcquiredOn = new DateTime(2026, 1, 23, 12, 0, 0, DateTimeKind.Utc),
            },

            // OK Computer (2 copies: 0 Available -> ready for Waitlist testing)
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.OkComputerMusicId,
                InventoryNumber = "MV-MUS-0005",
                Condition = ItemCondition.Good,
                Status = CopyStatus.Loaned,
                ShelfLocation = "Audio Rack 3 / Drawer 2",
                AcquiredOn = new DateTime(2026, 1, 25, 12, 0, 0, DateTimeKind.Utc),
            },
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.OkComputerMusicId,
                InventoryNumber = "MV-MUS-0006",
                Condition = ItemCondition.Fair,
                Status = CopyStatus.Reserved,
                ShelfLocation = "Hold Shelf",
                AcquiredOn = new DateTime(2026, 1, 26, 12, 0, 0, DateTimeKind.Utc),
                Notes = "J-card slightly worn; awaiting pickup",
            },

            // Blade Runner 2049 (2 copies: 1 Available, 1 Reserved)
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.BladeRunnerVideoId,
                InventoryNumber = "MV-VID-0001",
                Condition = ItemCondition.Mint,
                Status = CopyStatus.Available,
                ShelfLocation = "Video Vault 1 / Shelf A",
                AcquiredOn = new DateTime(2026, 1, 28, 12, 0, 0, DateTimeKind.Utc),
                Notes = "4K UHD + Blu-ray combo pack",
            },
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.BladeRunnerVideoId,
                InventoryNumber = "MV-VID-0002",
                Condition = ItemCondition.Good,
                Status = CopyStatus.Reserved,
                ShelfLocation = "Hold Shelf",
                AcquiredOn = new DateTime(2026, 1, 29, 12, 0, 0, DateTimeKind.Utc),
            },

            // Chernobyl (1 copy: Available)
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.ChernobylVideoId,
                InventoryNumber = "MV-VID-0003",
                Condition = ItemCondition.Mint,
                Status = CopyStatus.Available,
                ShelfLocation = "Video Vault 2 / Shelf C",
                AcquiredOn = new DateTime(2026, 2, 1, 12, 0, 0, DateTimeKind.Utc),
                Notes = "2-disc miniseries box set",
            },

            // The Matrix (2 copies: 1 Available, 1 InMaintenance)
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.MatrixVideoId,
                InventoryNumber = "MV-VID-0004",
                Condition = ItemCondition.Good,
                Status = CopyStatus.Available,
                ShelfLocation = "Video Vault 1 / Shelf B",
                AcquiredOn = new DateTime(2026, 2, 4, 12, 0, 0, DateTimeKind.Utc),
            },
            new PhysicalCopy
            {
                MediaItemId = SeedConstants.MatrixVideoId,
                InventoryNumber = "MV-VID-0005",
                Condition = ItemCondition.Damaged,
                Status = CopyStatus.InMaintenance,
                ShelfLocation = "Repair Desk",
                AcquiredOn = new DateTime(2026, 2, 5, 12, 0, 0, DateTimeKind.Utc),
                Notes = "Disc resurfacing scheduled",
            },
        };

        await dbContext.PhysicalCopies.AddRangeAsync(copies);
    }
}
