using MediaVault.Common.Enums;

namespace MediaVault.Web.ViewModels.Admin;

public class AdminCopyListItemViewModel
{
    public Guid Id { get; set; }

    public Guid MediaItemId { get; set; }

    public string MediaTitle { get; set; } = null!;

    public string MediaType { get; set; } = null!;

    public string InventoryNumber { get; set; } = null!;

    public ItemCondition Condition { get; set; }

    public CopyStatus Status { get; set; }

    public string? ShelfLocation { get; set; }

    public DateTime AcquiredOn { get; set; }

    public bool IsDeleted { get; set; }
}
