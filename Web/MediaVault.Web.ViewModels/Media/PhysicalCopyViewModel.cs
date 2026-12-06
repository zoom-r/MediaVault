using MediaVault.Common.Enums;

namespace MediaVault.Web.ViewModels.Media;

public class PhysicalCopyViewModel
{
    public Guid Id { get; set; }

    public string InventoryNumber { get; set; } = null!;

    public ItemCondition Condition { get; set; }

    public CopyStatus Status { get; set; }

    public string? ShelfLocation { get; set; }

    public string? Notes { get; set; }
}