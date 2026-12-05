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
    
    public DbSet<MediaItem> MediaItems { get; set; }
    public DbSet<PrintMedia>  PrintMedia { get; set; }
    public DbSet<MusicMedia> MusicMedia { get; set; }
    public DbSet<VideoMedia> VideoMedia { get; set; }
    public DbSet<PhysicalCopy> PhysicalCopy { get; set; }
    public DbSet<Loan> Loan { get; set; }
    public DbSet<WaitlistEntry> WaitlistEntries { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}