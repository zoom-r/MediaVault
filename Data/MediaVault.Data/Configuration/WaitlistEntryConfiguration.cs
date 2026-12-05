using MediaVault.Common.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MediaVault.Data.Models;

namespace MediaVault.Data.Configuration;

public class WaitlistEntryConfiguration: IEntityTypeConfiguration<WaitlistEntry>
{
    public void Configure(EntityTypeBuilder<WaitlistEntry> builder)
    {
        builder.ToTable("WaitlistEntries");
        builder.HasKey(w => w.Id);

        builder.Property(p => p.RequestedAt)
            .IsRequired();
        
        builder.Property(p => p.Status)
            .IsRequired()
            .HasDefaultValue(WaitlistStatus.Waiting)
            .HasSentinel(0);
        
        builder.HasOne(w => w.MediaItem)
            .WithMany(m => m.WaitlistEntries)
            .HasForeignKey(w => w.MediaItemId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(w => w.User)
            .WithMany(u => u.WaitlistEntries)
            .HasForeignKey(w => w.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        
        builder.HasIndex(w => new { w.MediaItemId, w.Status, w.RequestedAt });
    }
}

