using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediaVault.Data.Models;

[Comment("Application user extending ASP.NET Core Identity with profile details, loans, and waitlist entries")]
public class ApplicationUser: IdentityUser
{
    [Comment("User's first name")]
    public string FirstName { get; set; } = null!;

    [Comment("User's last name")] 
    public string LastName { get; set; } = null!;
    
    [Comment("User’s borrowing history & active loans")]
    public virtual ICollection<Loan> Loans { get; set; } = new HashSet<Loan>();

    [Comment("User’s active/past waitlist queue entries")]
    public virtual ICollection<WaitlistEntry> WaitlistEntries { get; set; } = new HashSet<WaitlistEntry>();
}