using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static MediaVault.Common.EntityValidationConstants.PhysicalCopy;
using MediaVault.Data.Models;
using MediaVault.Common.Enums;

namespace MediaVault.Data.Configuration;

public class PhysicalCopyConfiguration: IEntityTypeConfiguration<PhysicalCopy>
{
    public void Configure(EntityTypeBuilder<PhysicalCopy> builder)
    {
        builder.ToTable("PhysicalCopies");
        builder.HasKey(pc => pc.Id);
        
        builder.Property(p => p.InventoryNumber)
            .IsRequired()
            .HasMaxLength(InventoryNumberMaxLength);
        builder.HasIndex(p => p.InventoryNumber)
            .IsUnique();

        builder.Property(p => p.Condition)
            .IsRequired()
            .HasDefaultValue(ItemCondition.Good)
            .HasSentinel(0);

        builder.Property(p => p.Status)
            .IsRequired()
            .HasDefaultValue(CopyStatus.Available)
            .HasSentinel(0);
        
        builder.Property(p => p.ShelfLocation)
            .HasMaxLength(ShelfLocationMaxLength);
        
        builder.Property(p => p.Notes)
            .HasMaxLength(NotesMaxLength);
        
        builder.Property(p => p.IsDeleted)
            .HasDefaultValue(false);
        
        builder.HasOne(pc => pc.MediaItem)
            .WithMany(m => m.PhysicalCopies)
            .HasForeignKey(pc => pc.MediaItemId)
            .OnDelete(DeleteBehavior.Restrict);
        
        builder.HasIndex(pc => new { pc.MediaItemId, pc.Status });
    }
}