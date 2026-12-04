using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MediaVault.Data.Models;
using static MediaVault.Common.EntityValidationConstants.MediaItem;

namespace MediaVault.Data.Configuration;

public class MediaItemConfiguration: IEntityTypeConfiguration<MediaItem>
{
    public void Configure(EntityTypeBuilder<MediaItem> builder)
    {
        builder.ToTable("MediaItems");
        builder.HasKey(p => p.Id);

        // TPH Discriminator
        builder.HasDiscriminator<string>(DiscriminatorColumnName)
            .HasValue<PrintMedia>(PrintDiscriminatorValue)
            .HasValue<MusicMedia>(MusicDiscriminatorValue)
            .HasValue<VideoMedia>(VideoDiscriminatorValue);
        builder.Property(DiscriminatorColumnName)
            .HasMaxLength(DiscriminatorMaxLength);
        builder.HasIndex(DiscriminatorColumnName);
        
        builder.Property(p => p.Title)
            .IsRequired()
            .HasMaxLength(TitleMaxLength);
        builder.HasIndex(p => p.Title);

        builder.Property(p => p.Creator)
            .IsRequired()
            .HasMaxLength(CreatorMaxLength);
        
        builder.Property(p => p.Genre)
            .IsRequired()
            .HasMaxLength(GenreMaxLength);
        builder.HasIndex(p => p.Genre);

        builder.Property(p => p.ReleaseYear)
            .IsRequired();
        
        builder.Property(p => p.Description)
            .IsRequired()
            .HasMaxLength(DescriptionMaxLength);
        
        builder.Property(p => p.CoverImageUrl)
            .IsRequired(false)
            .HasMaxLength(CoverImageUrlMaxLength);

        builder.Property(p => p.CreatedOn)
            .IsRequired();

        builder.Property(p => p.IsDeleted)
            .HasDefaultValue(false);
    }
}

