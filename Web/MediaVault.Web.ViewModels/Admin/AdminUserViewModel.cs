namespace MediaVault.Web.ViewModels.Admin;

public class AdminUserViewModel
{
    public string Id { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string FullName { get; set; } = null!;

    public IEnumerable<string> Roles { get; set; } = [];

    public int ActiveLoansCount { get; set; }

    public bool IsAdministrator { get; set; }

    public bool IsCurrentUser { get; set; }
}
