using System.Reflection;
using MediaVault.Data.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MediaVault.Data;

public class ApplicationDbContext: IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
        
    }

    public virtual DbSet<MediaItem> MediaItems { get; set; } = null!;
    public virtual DbSet<PrintMedia> PrintMedia { get; set; } = null!;
    public virtual DbSet<MusicMedia> MusicMedia { get; set; } = null!;
    public virtual DbSet<VideoMedia> VideoMedia { get; set; } = null!;
    public virtual DbSet<PhysicalCopy> PhysicalCopies { get; set; } = null!;
    public virtual DbSet<Loan> Loans { get; set; } = null!;
    public virtual DbSet<WaitlistEntry> WaitlistEntries { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}