namespace MediaVault.Web.ViewModels.Admin;

public class AdminDashboardViewModel
{
    public int TotalMediaItems { get; set; }

    public int ActiveMediaItems { get; set; }

    public int TotalPhysicalCopies { get; set; }

    public int AvailableCopies { get; set; }

    public int ActiveLoansCount { get; set; }

    public int ActiveWaitlistCount { get; set; }

    public int TotalUsersCount { get; set; }
}
