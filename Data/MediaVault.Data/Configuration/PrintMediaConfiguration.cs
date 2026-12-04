using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static MediaVault.Common.EntityValidationConstants.PrintMedia;
using MediaVault.Data.Models;

namespace MediaVault.Data.Configuration;

public class PrintMediaConfiguration: IEntityTypeConfiguration<PrintMedia>
{
    public void Configure(EntityTypeBuilder<PrintMedia> builder)
    {
        builder.Property(p => p.ISBN)
            .HasMaxLength(IsbnMaxLength);
        
        builder.Property(p => p.Publisher)
            .HasMaxLength(PublisherMaxLength);
        
        builder.Property(p => p.Edition)
            .HasMaxLength(EditionMaxLength);
    }
}

