using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static MediaVault.Common.EntityValidationConstants.VideoMedia;
using MediaVault.Data.Models;

namespace MediaVault.Data.Configuration;

public class VideoMediaConfiguration: IEntityTypeConfiguration<VideoMedia>
{
    public void Configure(EntityTypeBuilder<VideoMedia> builder)
    {
        builder.Property(p => p.Studio)
            .HasMaxLength(StudioMaxLength);
        
        builder.Property(p => p.RegionCode)
            .HasMaxLength(RegionCodeMaxLength);
    }
}