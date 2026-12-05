using Microsoft.EntityFrameworkCore;
using MediaVault.Common.Enums;
using MediaVault.Data.Models.Contracts;

namespace MediaVault.Data.Models;

[Comment("Individual physical copy of a catalog media item tracked in inventory")]
public class PhysicalCopy: IDeletableEntity
{
    [Comment("Physical copy ID")]
    public Guid Id { get; set; } =  Guid.NewGuid();
    
    [Comment("Foreign key referencing the associated media item")]
    public Guid MediaItemId { get; set; }

    [Comment("Catalog media item that this physical copy belongs to")]
    public virtual MediaItem MediaItem { get; set; } = null!;
    
    [Comment("Unique library inventory or barcode identifier for this copy")]
    public string InventoryNumber { get; set; } = null!;

    [Comment("Physical condition of the copy")]
    public ItemCondition Condition { get; set; } = ItemCondition.Good;

    [Comment("Current circulation availability status of the copy")] 
    public CopyStatus Status { get; set; } = CopyStatus.Available;

    [Comment("Storage or shelf location for the copy, if assigned")]
    public string? ShelfLocation { get; set; }

    [Comment("UTC timestamp of when the copy was acquired by the library")]
    public DateTime AcquiredOn { get; set; } = DateTime.UtcNow;
    
    [Comment("Additional notes about the copy, if any")]
    public string? Notes { get; set; }
    
    [Comment("Soft-delete flag indicating whether this physical copy is deleted")]
    public bool IsDeleted { get; set; } = false;

    [Comment("Loan records associated with this physical copy")]
    public virtual ICollection<Loan> Loans { get; set; } = new HashSet<Loan>();
}