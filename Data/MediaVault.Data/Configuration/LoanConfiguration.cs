using MediaVault.Common.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static MediaVault.Common.EntityValidationConstants.Loan;
using MediaVault.Data.Models;

namespace MediaVault.Data.Configuration;

public class LoanConfiguration: IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.ToTable("Loans");
        builder.HasKey(p => p.Id);
        
        builder.Property(p => p.LoanDate)
            .IsRequired();
        
        builder.Property(p => p.DueDate)
            .IsRequired();
        
        builder.Property(p => p.ReturnDate)
            .IsRequired(false);

        builder.Property(p => p.Status)
            .IsRequired()
            .HasDefaultValue(LoanStatus.Active)
            .HasSentinel(0);
        
        builder.Property(p => p.Notes)
            .HasMaxLength(NotesMaxLength);
        
        builder.HasOne(l => l.PhysicalCopy)
            .WithMany(pc => pc.Loans)
            .HasForeignKey(l => l.PhysicalCopyId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(l => l.User)
            .WithMany(u => u.Loans)
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(l => new { l.UserId, l.Status });
        builder.HasIndex(l => new { l.PhysicalCopyId, l.Status });
    }
}

