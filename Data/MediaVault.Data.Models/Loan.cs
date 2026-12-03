using MediaVault.Common.Enums;
using Microsoft.EntityFrameworkCore;

namespace MediaVault.Data.Models;

[Comment("Borrowing loan record tracking a user's checkout and return of a physical copy")]
public class Loan
{
    [Comment("Loan record ID")]
    public Guid Id { get; set; } =  Guid.NewGuid();

    [Comment("Foreign key referencing the borrowed physical copy")]
    public Guid PhysicalCopyId { get; set; }

    [Comment("Physical copy borrowed in this loan")]
    public virtual PhysicalCopy PhysicalCopy { get; set; } = null!;

    [Comment("Foreign key referencing the user who borrowed the copy")]
    public string UserId { get; set; } = null!;

    [Comment("Application user who borrowed the physical copy")]
    public virtual ApplicationUser User { get; set; } = null!;

    [Comment("UTC timestamp when the loan started")]
    public DateTime LoanDate { get; set; } = DateTime.UtcNow;
 
    [Comment("UTC date or timestamp by which the copy should be returned")]
    public DateTime DueDate  { get; set; }
    
    [Comment("UTC timestamp when the copy was returned, if returned")]
    public DateTime? ReturnDate { get; set; }

    [Comment("Current status of the loan")]
    public LoanStatus Status { get; set; } = LoanStatus.Active;
    
    [Comment("Optional notes about the checkout, condition, or return")]
    public string? Notes { get; set; }
}