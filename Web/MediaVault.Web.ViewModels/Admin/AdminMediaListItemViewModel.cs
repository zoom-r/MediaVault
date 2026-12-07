namespace MediaVault.Web.ViewModels.Admin;

public class AdminMediaListItemViewModel
{
    public Guid Id { get; set; }

    public string Title { get; set; } = null!;

    public string Creator { get; set; } = null!;

    public string Genre { get; set; } = null!;

    public string MediaType { get; set; } = null!;

    public int ReleaseYear { get; set; }

    public int TotalCopies { get; set; }

    public int AvailableCopies { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedOn { get; set; }
}
