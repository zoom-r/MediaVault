using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MediaVault.Data.Models;
using static MediaVault.Common.EntityValidationConstants.ApplicationUser;

namespace MediaVault.Data.Configuration;

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(p => p.FirstName)
            .IsRequired()
            .HasMaxLength(FirstNameMaxLength);

        builder.Property(p => p.LastName)
            .IsRequired()
            .HasMaxLength(LastNameMaxLength);
    }
}