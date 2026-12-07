using System.ComponentModel.DataAnnotations;
using MediaVault.Common;
using MediaVault.Common.Enums;

namespace MediaVault.Web.ViewModels.Admin;

public class PhysicalCopyInputModel : IValidatableObject
{
    public Guid? Id { get; set; }

    [Required]
    [Display(Name = "Media Item")]
    public Guid MediaItemId { get; set; }

    [Required]
    [StringLength(
        EntityValidationConstants.PhysicalCopy.InventoryNumberMaxLength,
        MinimumLength = EntityValidationConstants.PhysicalCopy.InventoryNumberMinLength)]
    [Display(Name = "Inventory Number")]
    public string InventoryNumber { get; set; } = null!;

    [Required]
    public ItemCondition Condition { get; set; } = ItemCondition.Good;

    [Required]
    public CopyStatus Status { get; set; } = CopyStatus.Available;

    [StringLength(EntityValidationConstants.PhysicalCopy.ShelfLocationMaxLength)]
    [Display(Name = "Shelf Location")]
    public string? ShelfLocation { get; set; }

    [StringLength(EntityValidationConstants.PhysicalCopy.NotesMaxLength)]
    public string? Notes { get; set; }

    public IEnumerable<MediaSelectOptionViewModel> MediaOptions { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (this.MediaItemId == Guid.Empty)
        {
            yield return new ValidationResult(
                "Please select a media item.",
                [nameof(this.MediaItemId)]);
        }
    }
}
