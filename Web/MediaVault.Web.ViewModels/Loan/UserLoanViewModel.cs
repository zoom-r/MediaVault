using MediaVault.Common.Enums;

namespace MediaVault.Web.ViewModels.Loan;

public class UserLoanViewModel
{
    public Guid LoanId { get; set; }

    public Guid MediaItemId { get; set; }

    public string Title { get; set; } = null!;

    public string Creator { get; set; } = null!;

    public string MediaType { get; set; } = null!;

    public string? CoverImageUrl { get; set; }

    public string InventoryNumber { get; set; } = null!;

    public DateTime LoanDate { get; set; }

    public DateTime DueDate { get; set; }

    public DateTime? ReturnDate { get; set; }

    public LoanStatus Status { get; set; }

    public bool IsOverdue
        => this.Status == LoanStatus.Overdue ||
           (this.Status == LoanStatus.Active && this.DueDate < DateTime.UtcNow);

    public bool CanReturn
        => this.Status == LoanStatus.Active ||
           this.Status == LoanStatus.Overdue ||
           this.Status == LoanStatus.Reserved;
}