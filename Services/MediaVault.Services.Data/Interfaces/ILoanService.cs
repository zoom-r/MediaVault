using MediaVault.Services.Data.Models;
using MediaVault.Web.ViewModels.Loan;

namespace MediaVault.Services.Data.Interfaces;

public interface ILoanService
{
    Task<IEnumerable<UserLoanViewModel>> GetUserLoansAsync(string userId);

    Task<ServiceResult> ReserveCopyAsync(Guid mediaItemId, string userId);

    Task<ServiceResult> ReturnLoanAsync(Guid loanId, string userId);

    Task<bool> HasActiveLoanForMediaAsync(Guid mediaItemId, string userId);
}