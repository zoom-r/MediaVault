using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static MediaVault.Common.EntityValidationConstants.MusicMedia;
using MediaVault.Data.Models;

namespace MediaVault.Data.Configuration;

public class  MusicMediaConfiguration: IEntityTypeConfiguration<MusicMedia>
{
    public void Configure(EntityTypeBuilder<MusicMedia> builder)
    {
        builder.Property(p => p.RecordLabel)
            .HasMaxLength(RecordLabelMaxLength);
        
        builder.Property(p => p.CatalogNumber)
            .HasMaxLength(CatalogNumberMaxLength);
    }
}